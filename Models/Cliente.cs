using System.ComponentModel.DataAnnotations;

namespace PrestamoEspecial.Models;

public class Cliente
{
    public int Id { get; set; }

    [Required(ErrorMessage = "El nombre es obligatorio")]
    [StringLength(150)]
    [Display(Name = "Nombre del cliente")]
    public string Nombre { get; set; } = "";

    [StringLength(13)]
    [RegularExpression(@"^\d{3}-?\d{7}-?\d$", ErrorMessage = "La cédula debe tener 11 dígitos (000-0000000-0)")]
    [Display(Name = "Cédula")]
    public string? Cedula { get; set; }

    [StringLength(30)]
    [Display(Name = "Estado civil")]
    public string? EstadoCivil { get; set; }

    [StringLength(30)]
    [Phone(ErrorMessage = "Teléfono no válido")]
    [Display(Name = "Teléfono 1")]
    public string? Telefono1 { get; set; }

    [StringLength(30)]
    [Phone(ErrorMessage = "Teléfono no válido")]
    [Display(Name = "Teléfono 2")]
    public string? Telefono2 { get; set; }

    [StringLength(300)]
    [Display(Name = "Dirección")]
    public string? Direccion { get; set; }

    [StringLength(200)]
    [Display(Name = "Dónde trabaja")]
    public string? DondeTrabaja { get; set; }

    [StringLength(200)]
    [Display(Name = "Próximo a")]
    public string? ProximoA { get; set; }

    [StringLength(60)]
    [Display(Name = "Tipo de vehículo")]
    public string? VehiculoTipo { get; set; }

    [StringLength(60)]
    [Display(Name = "Marca")]
    public string? VehiculoMarca { get; set; }

    [StringLength(60)]
    [Display(Name = "Modelo")]
    public string? VehiculoModelo { get; set; }

    [StringLength(40)]
    [Display(Name = "Color")]
    public string? VehiculoColor { get; set; }

    [StringLength(10)]
    [Display(Name = "Año")]
    public string? VehiculoAnio { get; set; }

    [StringLength(40)]
    [Display(Name = "Chasis No.")]
    public string? VehiculoChasis { get; set; }

    [StringLength(40)]
    [Display(Name = "Placa y registro No.")]
    public string? VehiculoPlaca { get; set; }

    [StringLength(40)]
    [Display(Name = "Matrícula No.")]
    public string? VehiculoMatricula { get; set; }

    [StringLength(150)]
    [Display(Name = "Referencia 1")]
    public string? Referencia1 { get; set; }

    [StringLength(30)]
    [Phone(ErrorMessage = "Teléfono no válido")]
    [Display(Name = "Teléfono ref. 1")]
    public string? TelefonoRef1 { get; set; }

    [StringLength(150)]
    [Display(Name = "Referencia 2")]
    public string? Referencia2 { get; set; }

    [StringLength(30)]
    [Phone(ErrorMessage = "Teléfono no válido")]
    [Display(Name = "Teléfono ref. 2")]
    public string? TelefonoRef2 { get; set; }
}
