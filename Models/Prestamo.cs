using System.ComponentModel.DataAnnotations;

namespace PrestamoEspecial.Models;

public class Prestamo
{
    [Display(Name = "Número")]
    public int Id { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Seleccione un cliente de la lista")]
    [Display(Name = "Cliente")]
    public int ClienteId { get; set; }
    public Cliente? Cliente { get; set; }

    [Required(ErrorMessage = "La fecha es obligatoria")]
    public DateOnly Fecha { get; set; }

    [Range(typeof(decimal), "0.01", "999999999", ErrorMessage = "El monto debe ser mayor que cero")]
    public decimal Monto { get; set; }

    [Range(typeof(decimal), "0", "100", ErrorMessage = "El interés debe estar entre 0 y 100")]
    [Display(Name = "Interés (% mensual)")]
    public decimal Interes { get; set; }

    [Display(Name = "Frecuencia de pago")]
    public string Frecuencia { get; set; } = FrecuenciaMensual;

    public decimal Cuota { get; set; }

    public List<Cuota> Cuotas { get; set; } = [];
    public List<Pago> Pagos { get; set; } = [];

    public const string FrecuenciaMensual = "Mensual";

    public static decimal CalcularCuota(decimal monto, decimal interes) =>
        Math.Round(monto * interes / 100m, 2, MidpointRounding.AwayFromZero);
}
