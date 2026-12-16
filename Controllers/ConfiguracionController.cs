using Microsoft.AspNetCore.Mvc;
using PrestamoEspecial.Models;
using PrestamoEspecial.Services;

namespace PrestamoEspecial.Controllers;

public class ConfiguracionController(ConfiguracionService configuracion, PagareService pagares) : Controller
{
    public async Task<IActionResult> Index() => View(await configuracion.ObtenerAsync());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(Configuracion datos)
    {
        ValidarPlantilla(datos);
        if (!ModelState.IsValid) return View(datos);
        if (Normalizar(datos.PagareTexto) == Normalizar(PagareService.PlantillaPorDefecto)) datos.PagareTexto = null;
        await configuracion.GuardarAsync(datos);
        TempData["Ok"] = "Configuración guardada.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> RestaurarPagare()
    {
        var actual = await configuracion.ObtenerAsync();
        actual.PagareTexto = null;
        actual.PagareTitulo = PagareService.TituloPorDefecto;
        await configuracion.GuardarAsync(actual);
        TempData["Ok"] = "Se restauró la plantilla del pagaré por defecto.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult VistaPreviaPagare(Configuracion datos)
    {
        ValidarPlantilla(datos);
        if (!ModelState.IsValid)
            return Content("Hay datos no válidos en el formulario. Corríjalos y vuelva a intentar la vista previa.", "text/plain; charset=utf-8");

        var ejemplo = new Prestamo
        {
            Id = 1,
            Fecha = CuentaPrestamoService.Hoy,
            Monto = 10000m,
            Interes = 10m,
            Cuota = Prestamo.CalcularCuota(10000m, 10m),
            Cliente = new Cliente
            {
                Nombre = "Nombre de Ejemplo del Cliente",
                Cedula = "000-0000000-0",
                Direccion = "Calle de Ejemplo No. 1, Sector Centro",
                Telefono1 = "809-555-0100"
            }
        };
        return File(pagares.Generar(ejemplo, datos), "application/pdf");
    }

    private static string Normalizar(string? texto) => (texto ?? "").Replace("\r\n", "\n").Trim();

    private void ValidarPlantilla(Configuracion datos)
    {
        var desconocidas = PagareService.VariablesDesconocidas(datos.PagareTexto);
        if (desconocidas.Count > 0)
        {
            ModelState.AddModelError(nameof(Configuracion.PagareTexto),
                "Variables desconocidas: " + string.Join(", ", desconocidas.Select(v => "{{" + v + "}}")) +
                ". Use solo las variables de la lista.");
        }
    }
}
