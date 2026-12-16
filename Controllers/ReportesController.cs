using System.Globalization;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using PrestamoEspecial.Models;
using PrestamoEspecial.Services;

namespace PrestamoEspecial.Controllers;

public class ReportesController(CuentaPrestamoService cuentas) : Controller
{
    public async Task<IActionResult> Cartera(int pagina = 1, int tamano = Paginado<Prestamo>.TamanoPorDefecto, bool imprimir = false) =>
        VistaPaginada(await CarteraAsync(), pagina, tamano, imprimir);

    public async Task<IActionResult> CarteraCsv()
    {
        var filas = (await CarteraAsync()).Select(x => new[]
        {
            x.Prestamo.Id.ToString(), x.Prestamo.Cliente?.Nombre ?? "", Fecha(x.Prestamo.Fecha),
            Num(x.Prestamo.Monto), Num(x.Resumen.SaldoCapital), Num(x.Resumen.PorcentajeAbonado),
            Num(x.Resumen.CuotaVigente), Num(x.Resumen.InteresPendiente), Estado(x.Resumen.Estado)
        });
        return Csv("cartera-vigente",
            ["Préstamo", "Cliente", "Fecha", "Monto original", "Saldo capital", "% abonado", "Interés mensual vigente", "Interés pendiente", "Estado"],
            filas);
    }

    public async Task<IActionResult> Morosidad(int pagina = 1, int tamano = Paginado<Prestamo>.TamanoPorDefecto, bool imprimir = false) =>
        VistaPaginada(await MorososAsync(), pagina, tamano, imprimir);

    private ViewResult VistaPaginada(List<PrestamoConResumen> datos, int pagina, int tamano, bool imprimir)
    {
        ViewData["Pagina"] = Paginado<PrestamoConResumen>.De(datos, pagina, imprimir ? 0 : tamano);
        ViewData["AutoImprimir"] = imprimir;
        return View(datos);
    }

    public async Task<IActionResult> MorosidadCsv()
    {
        var filas = (await MorososAsync()).Select(x => new[]
        {
            x.Prestamo.Id.ToString(), x.Prestamo.Cliente?.Nombre ?? "",
            x.Prestamo.Cliente?.Telefono1 ?? "", x.Prestamo.Cliente?.Telefono2 ?? "",
            x.Resumen.MesesAtraso.ToString(), x.Resumen.DiasAtraso.ToString(),
            Num(x.Resumen.InteresPendiente), Num(x.Resumen.SaldoCapital),
            x.Prestamo.Pagos.Count == 0 ? "" : Fecha(x.Prestamo.Pagos.Max(p => p.Fecha))
        });
        return Csv("morosidad",
            ["Préstamo", "Cliente", "Teléfono 1", "Teléfono 2", "Meses sin pagar", "Días de atraso", "Interés pendiente", "Saldo capital", "Último pago"],
            filas);
    }

    private async Task<List<PrestamoConResumen>> CarteraAsync() =>
        (await cuentas.ListarConResumenAsync()).Where(x => x.Resumen.Estado != EstadoPrestamo.Saldado).ToList();

    private async Task<List<PrestamoConResumen>> MorososAsync() =>
        (await cuentas.ListarConResumenAsync())
        .Where(x => x.Resumen.Estado == EstadoPrestamo.Atrasado)
        .OrderByDescending(x => x.Resumen.DiasAtraso)
        .ThenByDescending(x => x.Resumen.InteresPendiente)
        .ToList();

    private static string Num(decimal v) => v.ToString("0.##", CultureInfo.InvariantCulture);
    private static string Fecha(DateOnly d) => d.ToString("dd/MM/yyyy");
    private static string Estado(EstadoPrestamo e) => e switch
    {
        EstadoPrestamo.Atrasado => "Atrasado",
        EstadoPrestamo.Saldado => "Saldado",
        _ => "Al día"
    };

    private FileContentResult Csv(string nombre, string[] encabezados, IEnumerable<string[]> filas)
    {
        static string Celda(string s) => "\"" + s.Replace("\"", "\"\"") + "\"";
        var sb = new StringBuilder();
        sb.AppendLine(string.Join(",", encabezados.Select(Celda)));
        foreach (var fila in filas) sb.AppendLine(string.Join(",", fila.Select(Celda)));
        var bytes = new UTF8Encoding(true).GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        return File(bytes, "text/csv", $"{nombre}-{DateTime.Today:yyyyMMdd}.csv");
    }
}
