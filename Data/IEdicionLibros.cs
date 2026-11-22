using OnlineBookstore.Models;

namespace OnlineBookstore.Data;

public interface IEdicionLibros
{
    Task<LibroFormulario?> BuscarAsync(long id, CancellationToken cancellationToken);
    Task<long> CrearAsync(LibroNuevoFormulario libro, CancellationToken cancellationToken);
    Task<bool> ActualizarAsync(long id, LibroFormulario libro, CancellationToken cancellationToken);
    Task<bool> DesactivarAsync(long id, CancellationToken cancellationToken);
}
