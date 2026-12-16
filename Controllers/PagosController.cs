using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PrestamoEspecial.Data;
using PrestamoEspecial.Models;
using PrestamoEspecial.Services;

namespace PrestamoEspecial.Controllers;

public class PagosController(AppDbContext db, CuentaPrestamoService cuentas, ReciboService recibos) : Controller
{
    public async Task<IActionResult> Index(string? q, int pagina = 1, int tamano = Paginado<Pago>.TamanoPorDefecto)
    {
        var prestamos = await db.Prestamos.AsNoTracking()
            .Include(p => p.Cliente).Include(p => p.Cuotas).Include(p => p.Pagos)
            .ToListAsync();

        var activos = prestamos
            .Select(p => new PrestamoConResumen(p, CuentaPrestamoService.Resumir(p)))
            .Where(x => x.Resumen.Estado != EstadoPrestamo.Saldado)
            .OrderByDescending(x => x.Resumen.Estado == EstadoPrestamo.Atrasado)
            .ThenByDescending(x => x.Resumen.DiasAtraso)
            .ThenBy(x => x.Prestamo.Id)
            .ToList();

        q = q?.Trim();
        var filtrados = activos;
        if (!string.IsNullOrEmpty(q))
        {
            var texto = Normalizar(q);
            var numero = int.TryParse(q.TrimStart('#').Trim(), out var n) ? n : (int?)null;
            filtrados = activos
                .Where(x => x.Prestamo.Id == numero || Normalizar(x.Prestamo.Cliente?.Nombre ?? "").Contains(texto))
                .ToList();
        }
        ViewData["q"] = q;
        ViewData["Filtrados"] = filtrados;
        ViewData["Pagina"] = Paginado<PrestamoConResumen>.De(filtrados, pagina, tamano);

        ViewData["Recientes"] = (await db.Pagos.AsNoTracking().Include(p => p.Prestamo!).ThenInclude(p => p.Cliente)
            .ToListAsync())
            .OrderByDescending(p => p.Fecha).ThenByDescending(p => p.Id).Take(15).ToList();

        return View(activos);
    }

    private static string Normalizar(string s) =>
        new string(s.Normalize(System.Text.NormalizationForm.FormD)
            .Where(c => System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c) != System.Globalization.UnicodeCategory.NonSpacingMark)
            .ToArray()).ToLowerInvariant();

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ActualizarCuotas()
    {
        var creadas = await cuentas.ActualizarTodasAsync();
        TempData["Ok"] = creadas == 0 ? "Las cuotas ya estaban al día." : $"Se generaron {creadas} cuota(s) nueva(s).";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ProbarImpresora()
    {
        try
        {
            await recibos.ImprimirPruebaAsync();
            TempData["Ok"] = $"Recibo de prueba enviado a la impresora '{await recibos.NombreImpresoraAsync()}'.";
        }
        catch (Exception ex) when (ex is InvalidOperationException or PlatformNotSupportedException)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Create(int? prestamoId)
    {
        if (prestamoId is null) return RedirectToAction(nameof(Index));
        if (!await db.Prestamos.AnyAsync(p => p.Id == prestamoId)) return NotFound();
        await cuentas.GenerarCuotasAsync(prestamoId.Value);
        return await VistaAsync(new Pago { PrestamoId = prestamoId.Value, Fecha = CuentaPrestamoService.Hoy });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Pago pago)
    {
        if (!await db.Prestamos.AnyAsync(p => p.Id == pago.PrestamoId)) return NotFound();

        if (ModelState.IsValid)
        {
            var (creado, error) = await cuentas.RegistrarPagoAsync(pago.PrestamoId, pago.Fecha, pago.Monto, pago.Nota);
            if (creado is not null)
            {
                TempData["Ok"] = $"Pago de {creado.Monto:N2} registrado: {creado.MontoInteres:N2} a interés y {creado.MontoCapital:N2} a capital.";
                return RedirectToAction(nameof(Recibo), new { id = creado.Id });
            }
            ModelState.AddModelError(nameof(Pago.Monto), error!);
        }
        return await VistaAsync(pago);
    }

    public async Task<IActionResult> Recibo(int id)
    {
        var pago = await CargarPagoAsync(id);
        if (pago is null) return NotFound();
        ViewData["Impresora"] = await recibos.NombreImpresoraAsync();
        return View(new ReciboVista(pago, (await recibos.GenerarAsync(pago, pago.Prestamo!.Cliente!.Nombre)).Vista));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Imprimir(int id)
    {
        var pago = await CargarPagoAsync(id);
        if (pago is null) return NotFound();
        try
        {
            await recibos.ImprimirAsync(pago, pago.Prestamo!.Cliente!.Nombre);
            TempData["Ok"] = $"Recibo enviado a la impresora '{await recibos.NombreImpresoraAsync()}'.";
        }
        catch (Exception ex) when (ex is InvalidOperationException or PlatformNotSupportedException)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Recibo), new { id });
    }

    private Task<Pago?> CargarPagoAsync(int id) =>
        db.Pagos.AsNoTracking().Include(p => p.Prestamo!).ThenInclude(p => p.Cliente).FirstOrDefaultAsync(p => p.Id == id);

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var prestamoId = await db.Pagos.Where(p => p.Id == id).Select(p => (int?)p.PrestamoId).FirstOrDefaultAsync();
        if (prestamoId is null || !await cuentas.EliminarPagoAsync(id)) return NotFound();
        TempData["Ok"] = "Pago eliminado y saldos recalculados.";
        return RedirectToAction("Details", "Prestamos", new { id = prestamoId });
    }

    private async Task<IActionResult> VistaAsync(Pago pago)
    {
        var prestamo = (await cuentas.CargarAsync(pago.PrestamoId))!;
        ViewData["Info"] = new PrestamoConResumen(prestamo, CuentaPrestamoService.Resumir(prestamo));
        return View(pago);
    }
}
