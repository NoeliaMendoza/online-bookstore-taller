using System.ComponentModel.DataAnnotations;

namespace OnlineBookstore.Models;

/// <summary>Datos requeridos para registrar una compra desde la API.</summary>
public sealed class CrearCompraApi
{
    [Required]
    [Range(typeof(long), "1", "9223372036854775807")]
    public long? ClienteId { get; init; }

    [Required]
    [Range(typeof(long), "1", "9223372036854775807")]
    public long? LibroId { get; init; }

    [Required]
    [Range(1, int.MaxValue)]
    public int? Cantidad { get; init; }

    public bool SimularFallo { get; init; }
}
