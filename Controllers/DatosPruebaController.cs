using Microsoft.AspNetCore.Mvc;
using PrestamoEspecial.Services;

namespace PrestamoEspecial.Controllers;

public class DatosPruebaController(DatosPruebaService datos, IWebHostEnvironment entorno) : Controller
{
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Generar()
    {
        if (!entorno.IsDevelopment()) return NotFound();
        try
        {
            var (clientes, prestamos, pagos) = await datos.GenerarAsync();
            TempData["Ok"] = $"Datos de prueba generados: {clientes} clientes, {prestamos} préstamos y {pagos} pagos.";
        }
        catch (InvalidOperationException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction("Index", "Configuracion");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Borrar()
    {
        if (!entorno.IsDevelopment()) return NotFound();
        var (clientes, prestamos, pagos) = await datos.BorrarAsync();
        TempData["Ok"] = $"Datos de prueba borrados: {clientes} clientes, {prestamos} préstamos y {pagos} pagos.";
        return RedirectToAction("Index", "Configuracion");
    }
}
