using Microsoft.EntityFrameworkCore;
using PrestamoEspecial.Data;
using PrestamoEspecial.Models;

namespace PrestamoEspecial.Services;

public class DatosPruebaService(AppDbContext db, CuentaPrestamoService cuentas)
{
    public const string Marca = "DATOS DE PRUEBA";

    private record Evento(int Mes, decimal Monto, string? Nota = null);
    private record Caso(int MesesAtras, int DiasAtras, decimal Monto, decimal Interes, params Evento[] Eventos);

    private static readonly (string Nombre, Caso[] Casos)[] Escenarios =
    [
        ("Ana Gómez Peña", [new Caso(5, 3, 1000, 10)]),
        ("Luis Pérez Matos", [new Caso(3, 0, 2500, 8,
            new Evento(1, 200, "Pago en efectivo"), new Evento(2, 200), new Evento(3, 200))]),
        ("María Rojas Díaz", [new Caso(2, 5, 800, 10, new Evento(1, 80))]),
        ("Carlos Díaz Santos", [new Caso(6, 0, 5000, 10,
            new Evento(1, 500), new Evento(2, 3000, "Abono a capital del 50%"),
            new Evento(3, 250), new Evento(4, 250), new Evento(5, 250), new Evento(6, 250))]),
        ("Rosa Martínez Núñez", [new Caso(4, 0, 1500, 12, new Evento(1, 180), new Evento(2, 180))]),
        ("Pedro Santana Cruz", [new Caso(3, 2, 1000, 10,
            new Evento(1, 100), new Evento(2, 100), new Evento(3, 1100, "Saldó el préstamo"))]),
        ("Altagracia Reyes Féliz", [new Caso(1, 10, 12000, 10, new Evento(1, 600, "Pago parcial"))]),
        ("Miguel Ángel Cruz Peña", [new Caso(9, 0, 2000, 8,
            new Evento(1, 160), new Evento(2, 160), new Evento(3, 160),
            new Evento(7, 160), new Evento(8, 160), new Evento(9, 160))]),
        ("Juan Pablo Féliz Ortiz", [new Caso(0, 0, 3000, 9)]),
        ("Sofía Batista Lora",
        [
            new Caso(2, 0, 1500, 10, new Evento(1, 150), new Evento(2, 150)),
            new Caso(1, 2, 700, 10)
        ]),
        ("Teresa Núñez Gil", [])
    ];

    public async Task<(int Clientes, int Prestamos, int Pagos)> GenerarAsync()
    {
        if (await db.Clientes.AnyAsync(c => c.DondeTrabaja == Marca))
            throw new InvalidOperationException("Ya existen datos de prueba. Bórrelos primero para generarlos de nuevo.");

        var hoy = CuentaPrestamoService.Hoy;
        int clientes = 0, prestamos = 0, pagos = 0;

        foreach (var (nombre, casos) in Escenarios)
        {
            clientes++;
            var cliente = new Cliente
            {
                Nombre = nombre,
                Cedula = $"999-{clientes:D7}-9",
                Telefono1 = $"809-555-01{clientes:D2}",
                Telefono2 = clientes % 2 == 0 ? $"829-555-02{clientes:D2}" : null,
                Direccion = $"Calle Los Pinos No. {clientes}, Sector Centro",
                DondeTrabaja = Marca,
                ProximoA = "Parque Central",
                Referencia1 = "Juan Almonte",
                TelefonoRef1 = "809-555-0301",
                Referencia2 = "Carmen Vargas",
                TelefonoRef2 = "809-555-0302"
            };
            db.Clientes.Add(cliente);
            await db.SaveChangesAsync();

            foreach (var caso in casos)
            {
                var fecha = hoy.AddMonths(-caso.MesesAtras).AddDays(-caso.DiasAtras);
                var prestamo = new Prestamo
                {
                    ClienteId = cliente.Id,
                    Fecha = fecha,
                    Monto = caso.Monto,
                    Interes = caso.Interes,
                    Frecuencia = Prestamo.FrecuenciaMensual,
                    Cuota = Prestamo.CalcularCuota(caso.Monto, caso.Interes)
                };
                db.Prestamos.Add(prestamo);
                await db.SaveChangesAsync();
                db.ChangeTracker.Clear();
                prestamos++;

                foreach (var evento in caso.Eventos.OrderBy(e => e.Mes))
                {
                    var fechaPago = fecha.AddMonths(evento.Mes);
                    if (fechaPago > hoy) fechaPago = hoy;
                    await cuentas.GenerarCuotasAsync(prestamo.Id, fechaPago);
                    var (pago, error) = await cuentas.RegistrarPagoAsync(prestamo.Id, fechaPago, evento.Monto, evento.Nota, fechaPago);
                    if (pago is null) throw new InvalidOperationException($"{nombre}: {error}");
                    db.ChangeTracker.Clear();
                    pagos++;
                }

                await cuentas.GenerarCuotasAsync(prestamo.Id);
                db.ChangeTracker.Clear();
            }
        }

        return (clientes, prestamos, pagos);
    }

    public async Task<(int Clientes, int Prestamos, int Pagos)> BorrarAsync()
    {
        var clientes = db.Clientes.Where(c => c.DondeTrabaja == Marca);
        var prestamos = db.Prestamos.Where(p => clientes.Any(c => c.Id == p.ClienteId));

        var pagos = await db.Pagos.Where(p => prestamos.Any(x => x.Id == p.PrestamoId)).ExecuteDeleteAsync();
        var nPrestamos = await prestamos.ExecuteDeleteAsync();
        var nClientes = await clientes.ExecuteDeleteAsync();
        return (nClientes, nPrestamos, pagos);
    }
}
