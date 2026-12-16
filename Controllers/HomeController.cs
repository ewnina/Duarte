using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using PrestamoEspecial.Models;
using PrestamoEspecial.Services;

namespace PrestamoEspecial.Controllers;

public class HomeController(DashboardService dashboard) : Controller
{
    public async Task<IActionResult> Index() => View(await dashboard.ObtenerAsync());

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
