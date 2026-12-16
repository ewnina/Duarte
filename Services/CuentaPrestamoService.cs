using Microsoft.EntityFrameworkCore;
using PrestamoEspecial.Data;
using PrestamoEspecial.Models;

namespace PrestamoEspecial.Services;

public enum EstadoPrestamo { AlDia, Atrasado, Saldado }

public record ResumenPrestamo(
    decimal CapitalOriginal,
    decimal CapitalAbonado,
    decimal SaldoCapital,
    decimal PorcentajeAbonado,
    int Etapa,
    decimal CuotaVigente,
    decimal InteresPendiente,
    int MesesAtraso,
    int DiasAtraso,
    EstadoPrestamo Estado,
    decimal TotalParaSaldar,
    DateOnly? ProximoInteres);

public record PrestamoConResumen(Prestamo Prestamo, ResumenPrestamo Resumen);

public class CuentaPrestamoService(AppDbContext db)
{
    private const decimal UmbralEtapa2 = 0.5m;

    public static DateOnly Hoy => DateOnly.FromDateTime(DateTime.Today);

    public static decimal CuotaParaCapitalAbonado(Prestamo p, decimal capitalAbonado) =>
        capitalAbonado >= p.Monto * UmbralEtapa2
            ? Math.Round(p.Cuota / 2m, 2, MidpointRounding.AwayFromZero)
            : p.Cuota;

    public static ResumenPrestamo Resumir(Prestamo p)
    {
        var abonado = p.Pagos.Sum(x => x.MontoCapital);
        var saldo = Math.Max(0m, p.Monto - abonado);
        var pendiente = p.Cuotas.Sum(c => c.Pendiente);
        var cuotasPendientes = p.Cuotas.Where(c => c.Pendiente > 0).OrderBy(c => c.Numero).ToList();
        var meses = cuotasPendientes.Count;
        var dias = meses > 0 ? Hoy.DayNumber - cuotasPendientes[0].FechaVencimiento.DayNumber : 0;
        var estado = saldo == 0 && pendiente == 0 ? EstadoPrestamo.Saldado
            : meses > 0 ? EstadoPrestamo.Atrasado
            : EstadoPrestamo.AlDia;
        var ultimo = p.Cuotas.Count == 0 ? 0 : p.Cuotas.Max(c => c.Numero);

        return new ResumenPrestamo(
            CapitalOriginal: p.Monto,
            CapitalAbonado: abonado,
            SaldoCapital: saldo,
            PorcentajeAbonado: p.Monto > 0 ? Math.Round(abonado / p.Monto * 100m, 1) : 0,
            Etapa: abonado >= p.Monto * UmbralEtapa2 ? 2 : 1,
            CuotaVigente: CuotaParaCapitalAbonado(p, abonado),
            InteresPendiente: pendiente,
            MesesAtraso: meses,
            DiasAtraso: dias,
            Estado: estado,
            TotalParaSaldar: saldo + pendiente,
            ProximoInteres: saldo > 0 ? p.Fecha.AddMonths(ultimo + 1) : null);
    }

    public async Task<List<PrestamoConResumen>> ListarConResumenAsync() =>
        (await db.Prestamos.AsNoTracking()
            .Include(p => p.Cliente).Include(p => p.Cuotas).Include(p => p.Pagos)
            .OrderBy(p => p.Id).ToListAsync())
        .Select(p => new PrestamoConResumen(p, Resumir(p)))
        .ToList();

    public Task<Prestamo?> CargarAsync(int prestamoId) =>
        db.Prestamos.Include(p => p.Cliente).Include(p => p.Cuotas).Include(p => p.Pagos)
            .FirstOrDefaultAsync(p => p.Id == prestamoId);

    public async Task<int> GenerarCuotasAsync(int prestamoId, DateOnly? hasta = null)
    {
        var p = await CargarAsync(prestamoId);
        if (p is null) return 0;
        var creadas = Generar(p, hasta);
        await db.SaveChangesAsync();
        return creadas;
    }

    public async Task<int> ActualizarTodasAsync()
    {
        var prestamos = await db.Prestamos.Include(p => p.Cuotas).Include(p => p.Pagos).ToListAsync();
        var total = prestamos.Sum(p => Generar(p));
        await db.SaveChangesAsync();
        return total;
    }

    public async Task<(Pago? Pago, string? Error)> RegistrarPagoAsync(int prestamoId, DateOnly fecha, decimal monto, string? nota, DateOnly? generarHasta = null)
    {
        var p = await CargarAsync(prestamoId);
        if (p is null) return (null, "El préstamo no existe.");
        if (monto <= 0) return (null, "El monto debe ser mayor que cero.");
        if (fecha < p.Fecha) return (null, "La fecha del pago no puede ser anterior a la fecha del préstamo.");
        if (fecha > Hoy) return (null, "La fecha del pago no puede ser futura.");

        Generar(p, generarHasta);
        var maximo = Resumir(p).TotalParaSaldar;
        var pago = new Pago { PrestamoId = p.Id, Fecha = fecha, Monto = monto, Nota = nota };
        p.Pagos.Add(pago);
        AplicarPagos(p, p.Pagos);

        if (pago.MontoInteres + pago.MontoCapital != pago.Monto)
        {
            db.ChangeTracker.Clear();
            return (null, $"El monto excede lo que se debe a esa fecha (máximo para saldar: {maximo:N2}).");
        }

        var despues = Resumir(p);
        pago.SaldoCapitalDespues = despues.SaldoCapital;
        pago.InteresPendienteDespues = despues.InteresPendiente;

        await db.SaveChangesAsync();
        return (pago, null);
    }

    public async Task<bool> EliminarPagoAsync(int pagoId)
    {
        var pago = await db.Pagos.FindAsync(pagoId);
        if (pago is null) return false;
        var p = await CargarAsync(pago.PrestamoId);
        if (p is null) return false;

        AplicarPagos(p, p.Pagos.Where(x => x.Id != pagoId).ToList());
        db.Pagos.Remove(pago);
        await db.SaveChangesAsync();
        return true;
    }

    private static int Generar(Prestamo p, DateOnly? hasta = null)
    {
        if (p.Cuota <= 0) return 0;
        var hoy = hasta ?? Hoy;
        var n = p.Cuotas.Count == 0 ? 0 : p.Cuotas.Max(c => c.Numero);
        var creadas = 0;
        while (true)
        {
            n++;
            var vencimiento = p.Fecha.AddMonths(n);
            if (vencimiento > hoy) break;
            var abonado = p.Pagos.Where(x => x.Fecha <= vencimiento).Sum(x => x.MontoCapital);
            if (p.Monto - abonado <= 0) break;
            p.Cuotas.Add(new Cuota
            {
                PrestamoId = p.Id,
                Numero = n,
                FechaVencimiento = vencimiento,
                Monto = CuotaParaCapitalAbonado(p, abonado)
            });
            creadas++;
        }
        return creadas;
    }

    private static void AplicarPagos(Prestamo p, IEnumerable<Pago> pagos)
    {
        foreach (var c in p.Cuotas) c.Pagado = 0;
        decimal capitalAcumulado = 0;

        foreach (var pago in pagos.OrderBy(x => x.Fecha).ThenBy(x => x.Id == 0 ? int.MaxValue : x.Id))
        {
            var restante = pago.Monto;
            decimal interes = 0;

            foreach (var c in p.Cuotas.Where(c => c.FechaVencimiento <= pago.Fecha).OrderBy(c => c.Numero))
            {
                if (restante <= 0) break;
                var aplicar = Math.Min(restante, c.Pendiente);
                if (aplicar <= 0) continue;
                c.Pagado += aplicar;
                restante -= aplicar;
                interes += aplicar;
            }

            var capital = Math.Max(0m, Math.Min(restante, p.Monto - capitalAcumulado));
            pago.MontoInteres = interes;
            pago.MontoCapital = capital;
            capitalAcumulado += capital;
        }
    }
}
