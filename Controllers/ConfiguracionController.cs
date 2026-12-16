using Microsoft.AspNetCore.Mvc;
using PrestamoEspecial.Models;
using PrestamoEspecial.Services;

namespace PrestamoEspecial.Controllers;

public class ConfiguracionController(ConfiguracionService configuracion) : Controller
{
    public async Task<IActionResult> Index() => View(await configuracion.ObtenerAsync());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(Configuracion datos)
    {
        if (!ModelState.IsValid) return View(datos);
        await configuracion.GuardarAsync(datos);
        TempData["Ok"] = "Configuración guardada.";
        return RedirectToAction(nameof(Index));
    }
}
