using System.ComponentModel.DataAnnotations;

namespace OnlineBookstore.Models;

public sealed class CompraFormulario
{
    [Required(ErrorMessage = "Selecciona un cliente.")]
    public long? ClienteId { get; set; }

    [Required(ErrorMessage = "Selecciona un libro.")]
    public long? LibroId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "La cantidad debe ser mayor que cero.")]
    public int Cantidad { get; set; } = 1;

    public bool SimularFallo { get; set; }
}
