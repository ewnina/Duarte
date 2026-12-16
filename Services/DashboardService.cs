using Microsoft.EntityFrameworkCore;
using PrestamoEspecial.Data;
using PrestamoEspecial.Models;

namespace PrestamoEspecial.Services;

public record MesCobro(DateOnly Mes, decimal Interes, decimal Capital)
{
    public decimal Total => Interes + Capital;
}

public record DashboardDatos(
    DateOnly Hoy,
    int Clientes,
    int Activos,
    int Saldados,
    int Atrasados,
    decimal CapitalEnCalle,
    decimal InteresPendiente,
    decimal InteresMensualEsperado,
    decimal CobradoMes,
    decimal CobradoMesAnterior,
    IReadOnlyList<MesCobro> Meses,
    IReadOnlyList<PrestamoConResumen> TopAtrasados,
    IReadOnlyList<Pago> UltimosPagos);

public class DashboardService(AppDbContext db)
{
    private const int MesesGrafico = 6;

    public async Task<DashboardDatos> ObtenerAsync()
    {
        var hoy = CuentaPrestamoService.Hoy;

        var prestamos = (await db.Prestamos.AsNoTracking()
                .Include(p => p.Cliente).Include(p => p.Cuotas).Include(p => p.Pagos)
                .ToListAsync())
            .Select(p => new PrestamoConResumen(p, CuentaPrestamoService.Resumir(p)))
            .ToList();

        var activos = prestamos.Where(x => x.Resumen.Estado != EstadoPrestamo.Saldado).ToList();
        var atrasados = activos.Where(x => x.Resumen.Estado == EstadoPrestamo.Atrasado).ToList();

        var primerMes = new DateOnly(hoy.Year, hoy.Month, 1).AddMonths(-(MesesGrafico - 1));
        var pagos = (await db.Pagos.AsNoTracking().Include(p => p.Prestamo!).ThenInclude(p => p.Cliente).ToListAsync());

        var meses = Enumerable.Range(0, MesesGrafico)
            .Select(i => primerMes.AddMonths(i))
            .Select(m =>
            {
                var delMes = pagos.Where(p => p.Fecha.Year == m.Year && p.Fecha.Month == m.Month).ToList();
                return new MesCobro(m, delMes.Sum(p => p.MontoInteres), delMes.Sum(p => p.MontoCapital));
            })
            .ToList();

        return new DashboardDatos(
            Hoy: hoy,
            Clientes: await db.Clientes.CountAsync(),
            Activos: activos.Count,
            Saldados: prestamos.Count - activos.Count,
            Atrasados: atrasados.Count,
            CapitalEnCalle: activos.Sum(x => x.Resumen.SaldoCapital),
            InteresPendiente: activos.Sum(x => x.Resumen.InteresPendiente),
            InteresMensualEsperado: activos.Where(x => x.Resumen.SaldoCapital > 0).Sum(x => x.Resumen.CuotaVigente),
            CobradoMes: meses[^1].Total,
            CobradoMesAnterior: meses[^2].Total,
            Meses: meses,
            TopAtrasados: atrasados.OrderByDescending(x => x.Resumen.DiasAtraso).ThenByDescending(x => x.Resumen.InteresPendiente).Take(5).ToList(),
            UltimosPagos: pagos.OrderByDescending(p => p.Fecha).ThenByDescending(p => p.Id).Take(5).ToList());
    }
}
