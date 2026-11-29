using System.ComponentModel.DataAnnotations;

namespace OnlineBookstore.Models;

public class LibroFormulario
{
    [Required(ErrorMessage = "Ingresa el título.")]
    [StringLength(200)]
    [Display(Name = "Título")]
    public string Titulo { get; set; } = "";

    [Required(ErrorMessage = "Ingresa el autor.")]
    [StringLength(150)]
    public string Autor { get; set; } = "";

    [Required(ErrorMessage = "Ingresa el precio.")]
    [Range(typeof(decimal), "0", "99999999.99", ParseLimitsInInvariantCulture = true,
        ErrorMessage = "Ingresa un precio entre 0 y 99999999,99.")]
    public decimal? Precio { get; set; }
}

public sealed class LibroNuevoFormulario : LibroFormulario
{
    [Required(ErrorMessage = "Ingresa el stock inicial.")]
    [Range(0, int.MaxValue, ErrorMessage = "El stock inicial debe ser mayor o igual a cero.")]
    [Display(Name = "Stock inicial")]
    public int? Stock { get; set; }

    [RegularExpression(@"\A(?:[0-9]{9}[0-9Xx]|[0-9]{13})\z",
        ErrorMessage = "Ingresa un ISBN-10 o ISBN-13 sin espacios ni guiones.")]
    public string? Isbn { get; set; }
}
