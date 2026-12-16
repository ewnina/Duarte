using System.ComponentModel.DataAnnotations;

namespace PrestamoEspecial.Models;

public class Configuracion
{
    public int Id { get; set; }

    [Required(ErrorMessage = "El nombre de la empresa es obligatorio")]
    [StringLength(150)]
    [Display(Name = "Nombre de la empresa")]
    public string Empresa { get; set; } = "";

    [StringLength(30)]
    [Display(Name = "RNC")]
    public string? Rnc { get; set; }

    [StringLength(250)]
    [Display(Name = "Dirección")]
    public string? Direccion { get; set; }

    [StringLength(30)]
    [Display(Name = "Teléfono")]
    public string? Telefono { get; set; }

    [StringLength(100)]
    [Display(Name = "Ciudad (lugar de firma y jurisdicción)")]
    public string? Ciudad { get; set; }

    [StringLength(150)]
    [Display(Name = "Representante (firma del acreedor)")]
    public string? Representante { get; set; }

    [StringLength(30)]
    [Display(Name = "Cédula del representante")]
    public string? RepresentanteCedula { get; set; }

    [Required(ErrorMessage = "El símbolo de moneda es obligatorio")]
    [StringLength(10)]
    [Display(Name = "Símbolo de moneda")]
    public string MonedaSimbolo { get; set; } = "RD$";

    [Required(ErrorMessage = "El nombre de la moneda es obligatorio")]
    [StringLength(50)]
    [Display(Name = "Nombre de la moneda (plural)")]
    public string MonedaNombre { get; set; } = "PESOS DOMINICANOS";

    [Required(ErrorMessage = "El título del documento es obligatorio")]
    [StringLength(60)]
    [Display(Name = "Título del documento")]
    public string PagareTitulo { get; set; } = "PAGARÉ";

    [StringLength(20000, ErrorMessage = "El texto es demasiado largo (máximo 20,000 caracteres)")]
    [Display(Name = "Texto del pagaré")]
    public string? PagareTexto { get; set; }

    [Display(Name = "Incluir firmas de testigos")]
    public bool PagareTestigos { get; set; } = true;

    [Display(Name = "Incluir legalización notarial")]
    public bool PagareNotario { get; set; } = true;

    [Required(ErrorMessage = "El nombre de la impresora es obligatorio")]
    [StringLength(150)]
    [Display(Name = "Nombre de la impresora en Windows")]
    public string Impresora { get; set; } = "";

    [Range(20, 80, ErrorMessage = "Entre 20 y 80 columnas")]
    [Display(Name = "Columnas del recibo")]
    public int Columnas { get; set; } = 40;

    [Display(Name = "Cortar el papel al terminar")]
    public bool CortarPapel { get; set; } = true;

    [Range(0, 30, ErrorMessage = "Entre 0 y 30 líneas")]
    [Display(Name = "Líneas de avance al final")]
    public int LineasFinales { get; set; } = 4;
}
