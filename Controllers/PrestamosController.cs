using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PrestamoEspecial.Data;
using PrestamoEspecial.Models;
using PrestamoEspecial.Services;

namespace PrestamoEspecial.Controllers;

public class PrestamosController(AppDbContext db, CuentaPrestamoService cuentas, PagareService pagares, ConfiguracionService configuracion) : Controller
{
    public async Task<IActionResult> Index(int pagina = 1, int tamano = Paginado<Prestamo>.TamanoPorDefecto)
    {
        var prestamos = await db.Prestamos.AsNoTracking()
            .Include(p => p.Cliente).Include(p => p.Cuotas).Include(p => p.Pagos)
            .OrderByDescending(p => p.Id).ToListAsync();
        var filas = prestamos.Select(p => new PrestamoConResumen(p, CuentaPrestamoService.Resumir(p))).ToList();
        return View(Paginado<PrestamoConResumen>.De(filas, pagina, tamano));
    }

    public async Task<IActionResult> Details(int? id)
    {
        var prestamo = id is null ? null : await cuentas.CargarAsync(id.Value);
        return prestamo is null ? NotFound() : View(new PrestamoConResumen(prestamo, CuentaPrestamoService.Resumir(prestamo)));
    }

    public async Task<IActionResult> Pagare(int id)
    {
        var prestamo = await cuentas.CargarAsync(id);
        if (prestamo is null) return NotFound();
        return File(pagares.Generar(prestamo, await configuracion.ObtenerAsync()), "application/pdf");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ActualizarCuotas(int id)
    {
        if (!await db.Prestamos.AnyAsync(p => p.Id == id)) return NotFound();
        var creadas = await cuentas.GenerarCuotasAsync(id);
        TempData["Ok"] = creadas == 0 ? "Las cuotas ya estaban al día." : $"Se generaron {creadas} cuota(s).";
        return RedirectToAction(nameof(Details), new { id });
    }

    public IActionResult Create()
    {
        var prestamo = new Prestamo { Fecha = DateOnly.FromDateTime(DateTime.Today) };
        prestamo.Id = 0;
        return View(prestamo);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Prestamo prestamo)
    {
        await ValidarClienteAsync(prestamo);
        if (!ModelState.IsValid) return await VistaConClienteAsync(prestamo);

        prestamo.Id = 0;
        prestamo.Cliente = null;
        prestamo.Cuotas = [];
        prestamo.Pagos = [];
        prestamo.Frecuencia = Prestamo.FrecuenciaMensual;
        prestamo.Cuota = Prestamo.CalcularCuota(prestamo.Monto, prestamo.Interes);
        db.Prestamos.Add(prestamo);
        await db.SaveChangesAsync();
        TempData["Ok"] = $"Préstamo #{prestamo.Id} creado correctamente.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int? id)
    {
        var prestamo = id is null ? null : await db.Prestamos.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id);
        return prestamo is null ? NotFound() : await VistaConClienteAsync(prestamo);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Prestamo input)
    {
        var prestamo = await db.Prestamos.FindAsync(id);
        if (prestamo is null) return NotFound();

        var bloqueado = await TieneMovimientosAsync(id);
        input.Id = id;
        if (bloqueado)
        {
            input.Fecha = prestamo.Fecha;
            input.Monto = prestamo.Monto;
            input.Interes = prestamo.Interes;
            ModelState.Clear();
            TryValidateModel(input);
        }
        await ValidarClienteAsync(input);
        if (!ModelState.IsValid) return await VistaConClienteAsync(input);

        prestamo.ClienteId = input.ClienteId;
        if (!bloqueado)
        {
            prestamo.Fecha = input.Fecha;
            prestamo.Monto = input.Monto;
            prestamo.Interes = input.Interes;
            prestamo.Cuota = Prestamo.CalcularCuota(input.Monto, input.Interes);
        }
        await db.SaveChangesAsync();
        TempData["Ok"] = $"Préstamo #{id} actualizado correctamente.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var prestamo = await db.Prestamos.FindAsync(id);
        if (prestamo is null) return NotFound();
        if (await db.Pagos.AnyAsync(p => p.PrestamoId == id))
        {
            TempData["Error"] = $"No se puede eliminar el préstamo #{id}: tiene pagos registrados.";
            return RedirectToAction(nameof(Index));
        }
        db.Prestamos.Remove(prestamo);
        await db.SaveChangesAsync();
        TempData["Ok"] = $"Préstamo #{id} eliminado.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<bool> TieneMovimientosAsync(int id) =>
        await db.Cuotas.AnyAsync(c => c.PrestamoId == id) || await db.Pagos.AnyAsync(p => p.PrestamoId == id);

    private async Task ValidarClienteAsync(Prestamo p)
    {
        if (p.ClienteId > 0 && !await db.Clientes.AnyAsync(c => c.Id == p.ClienteId))
            ModelState.AddModelError(nameof(Prestamo.ClienteId), "El cliente seleccionado no existe");
    }

    private async Task<IActionResult> VistaConClienteAsync(Prestamo p)
    {
        ViewData["ClienteNombre"] = p.ClienteId > 0
            ? await db.Clientes.Where(c => c.Id == p.ClienteId).Select(c => c.Nombre).FirstOrDefaultAsync()
            : null;
        ViewData["Bloqueado"] = p.Id > 0 && await TieneMovimientosAsync(p.Id);
        return View(p);
    }
}
