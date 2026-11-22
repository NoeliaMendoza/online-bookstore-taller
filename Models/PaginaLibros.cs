namespace OnlineBookstore.Models;

public sealed record PaginaLibros(IReadOnlyList<LibroCatalogo> Libros, long Numero, long TotalPaginas, long TotalLibros, string? Busqueda);
