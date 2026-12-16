using System.ComponentModel.DataAnnotations;

namespace PrestamoEspecial.Models;

public class Pago
{
    public int Id { get; set; }

    public int PrestamoId { get; set; }
    public Prestamo? Prestamo { get; set; }

    [Required(ErrorMessage = "La fecha es obligatoria")]
    public DateOnly Fecha { get; set; }

    [Range(typeof(decimal), "0.01", "999999999", ErrorMessage = "El monto debe ser mayor que cero")]
    public decimal Monto { get; set; }

    [Display(Name = "Aplicado a interés")]
    public decimal MontoInteres { get; set; }

    [Display(Name = "Aplicado a capital")]
    public decimal MontoCapital { get; set; }

    public decimal SaldoCapitalDespues { get; set; }
    public decimal InteresPendienteDespues { get; set; }

    [StringLength(200)]
    public string? Nota { get; set; }
}
