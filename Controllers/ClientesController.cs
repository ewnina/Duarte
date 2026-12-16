using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PrestamoEspecial.Data;
using PrestamoEspecial.Models;

namespace PrestamoEspecial.Controllers;

public class ClientesController(AppDbContext db) : Controller
{
    public async Task<IActionResult> Index(string? q, int pagina = 1, int tamano = Paginado<Cliente>.TamanoPorDefecto)
    {
        var query = db.Clientes.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(q))
        {
            q = q.Trim();
            query = query.Where(c => EF.Functions.Like(c.Nombre, $"%{q}%")
                || EF.Functions.Like(c.Cedula, $"%{q}%")
                || EF.Functions.Like(c.Telefono1, $"%{q}%")
                || EF.Functions.Like(c.Telefono2, $"%{q}%"));
        }
        ViewData["q"] = q;
        return View(await Paginado<Cliente>.DeAsync(query.OrderBy(c => c.Nombre).ThenBy(c => c.Id), pagina, tamano));
    }

    [HttpGet]
    public async Task<IActionResult> Buscar(string? term)
    {
        term = term?.Trim();
        if (string.IsNullOrEmpty(term)) return Json(Array.Empty<object>());
        var items = await db.Clientes.AsNoTracking()
            .Where(c => EF.Functions.Like(c.Nombre, $"%{term}%") || EF.Functions.Like(c.Cedula, $"%{term}%") || EF.Functions.Like(c.Telefono1, $"%{term}%"))
            .OrderBy(c => c.Nombre)
            .Take(10)
            .Select(c => new { id = c.Id, nombre = c.Nombre, telefono = c.Telefono1 })
            .ToListAsync();
        return Json(items);
    }

    public async Task<IActionResult> Details(int? id)
    {
        var cliente = id is null ? null : await db.Clientes.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id);
        return cliente is null ? NotFound() : View(cliente);
    }

    public IActionResult Create() => View(new Cliente());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Cliente cliente)
    {
        if (!ModelState.IsValid) return View(cliente);
        cliente.Cedula = FormatearCedula(cliente.Cedula);
        cliente.Id = 0;
        db.Clientes.Add(cliente);
        await db.SaveChangesAsync();
        TempData["Ok"] = "Cliente creado correctamente.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int? id)
    {
        var cliente = id is null ? null : await db.Clientes.FindAsync(id);
        return cliente is null ? NotFound() : View(cliente);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Cliente cliente)
    {
        if (id != cliente.Id) return NotFound();
        if (!ModelState.IsValid) return View(cliente);
        if (!await db.Clientes.AnyAsync(c => c.Id == id)) return NotFound();
        cliente.Cedula = FormatearCedula(cliente.Cedula);
        db.Update(cliente);
        await db.SaveChangesAsync();
        TempData["Ok"] = "Cliente actualizado correctamente.";
        return RedirectToAction(nameof(Index));
    }

    private static string? FormatearCedula(string? valor)
    {
        var digitos = new string((valor ?? "").Where(char.IsDigit).ToArray());
        return digitos.Length == 11 ? $"{digitos[..3]}-{digitos[3..10]}-{digitos[10]}" : null;
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var cliente = await db.Clientes.FindAsync(id);
        if (cliente is null) return NotFound();
        if (await db.Prestamos.AnyAsync(p => p.ClienteId == id))
        {
            TempData["Error"] = "No se puede eliminar: el cliente tiene préstamos registrados.";
            return RedirectToAction(nameof(Index));
        }
        db.Clientes.Remove(cliente);
        await db.SaveChangesAsync();
        TempData["Ok"] = "Cliente eliminado.";
        return RedirectToAction(nameof(Index));
    }
}
