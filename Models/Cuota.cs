using System.ComponentModel.DataAnnotations.Schema;

namespace PrestamoEspecial.Models;

public class Cuota
{
    public int Id { get; set; }
    public int PrestamoId { get; set; }
    public Prestamo? Prestamo { get; set; }
    public int Numero { get; set; }
    public DateOnly FechaVencimiento { get; set; }
    public decimal Monto { get; set; }
    public decimal Pagado { get; set; }

    [NotMapped]
    public decimal Pendiente => Monto - Pagado;
}
