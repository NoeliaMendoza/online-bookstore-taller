using OnlineBookstore.Models;

namespace OnlineBookstore.Data;

public interface ICatalogoLibros
{
    Task<LibroCatalogo?> BuscarActivoAsync(long id, CancellationToken cancellationToken);
    Task<IReadOnlyList<LibroCatalogo>> ListarAsync(CancellationToken cancellationToken);
    Task<PaginaLibros> ListarPaginaAsync(long pagina, string? busqueda, CancellationToken cancellationToken);
}
