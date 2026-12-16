using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using PrestamoEspecial.Data;
using PrestamoEspecial.Models;

namespace PrestamoEspecial.Services;

public class ConfiguracionService(AppDbContext db, IOptions<ReciboOptions> iniciales)
{
    public async Task<Configuracion> ObtenerAsync()
    {
        var config = await db.Configuraciones.AsNoTracking().FirstOrDefaultAsync();
        if (config is not null) return config;

        var o = iniciales.Value;
        config = new Configuracion
        {
            Empresa = o.Empresa,
            Direccion = NullSiVacio(o.Direccion),
            Telefono = NullSiVacio(o.Telefono),
            Impresora = o.Impresora,
            Columnas = o.Columnas,
            CortarPapel = o.CortarPapel,
            LineasFinales = o.LineasFinales
        };
        db.Configuraciones.Add(config);
        await db.SaveChangesAsync();
        db.Entry(config).State = EntityState.Detached;
        return config;
    }

    public async Task GuardarAsync(Configuracion datos)
    {
        var actual = await db.Configuraciones.FirstOrDefaultAsync();
        if (actual is null)
        {
            datos.Id = 0;
            db.Configuraciones.Add(datos);
        }
        else
        {
            datos.Id = actual.Id;
            db.Entry(actual).CurrentValues.SetValues(datos);
        }
        await db.SaveChangesAsync();
    }

    private static string? NullSiVacio(string? s) => string.IsNullOrWhiteSpace(s) ? null : s;
}
