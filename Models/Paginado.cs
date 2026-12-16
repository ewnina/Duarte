using Microsoft.EntityFrameworkCore;

namespace PrestamoEspecial.Models;

public interface IPaginacion
{
    int Pagina { get; }
    int Tamano { get; }
    int Total { get; }
    int TotalPaginas { get; }
    int Desde { get; }
    int Hasta { get; }
}

public class Paginado<T> : IPaginacion
{
    public const int TamanoPorDefecto = 25;
    public static readonly int[] Tamanos = [10, 25, 50, 100, 0];

    public IReadOnlyList<T> Items { get; private init; } = [];
    public int Pagina { get; private init; }
    public int Tamano { get; private init; }
    public int Total { get; private init; }

    public int TotalPaginas => Tamano <= 0 ? 1 : Math.Max(1, (int)Math.Ceiling(Total / (double)Tamano));
    public int Desde => Total == 0 ? 0 : (Tamano <= 0 ? 1 : (Pagina - 1) * Tamano + 1);
    public int Hasta => Tamano <= 0 ? Total : Math.Min(Pagina * Tamano, Total);

    public static Paginado<T> De(IReadOnlyCollection<T> fuente, int pagina, int tamano)
    {
        tamano = NormalizarTamano(tamano);
        var total = fuente.Count;
        pagina = NormalizarPagina(pagina, total, tamano);
        var items = tamano <= 0 ? fuente.ToList() : fuente.Skip((pagina - 1) * tamano).Take(tamano).ToList();
        return new Paginado<T> { Items = items, Pagina = pagina, Tamano = tamano, Total = total };
    }

    public static async Task<Paginado<T>> DeAsync(IQueryable<T> consulta, int pagina, int tamano)
    {
        tamano = NormalizarTamano(tamano);
        var total = await consulta.CountAsync();
        pagina = NormalizarPagina(pagina, total, tamano);
        var items = tamano <= 0
            ? await consulta.ToListAsync()
            : await consulta.Skip((pagina - 1) * tamano).Take(tamano).ToListAsync();
        return new Paginado<T> { Items = items, Pagina = pagina, Tamano = tamano, Total = total };
    }

    private static int NormalizarTamano(int tamano) => Tamanos.Contains(tamano) ? tamano : TamanoPorDefecto;

    private static int NormalizarPagina(int pagina, int total, int tamano)
    {
        if (tamano <= 0) return 1;
        var ultima = Math.Max(1, (int)Math.Ceiling(total / (double)tamano));
        return Math.Clamp(pagina, 1, ultima);
    }
}
