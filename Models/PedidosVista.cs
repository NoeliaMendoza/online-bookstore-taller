namespace OnlineBookstore.Models;

public sealed record PedidoResumen(long Id, string Cliente, DateTime FechaUtc, string Estado,
    long Unidades, decimal Total);
public sealed record LineaPedido(long LibroId, string Titulo, int Cantidad, decimal Precio);
public sealed record PedidoDetalle(PedidoResumen Pedido, IReadOnlyList<LineaPedido> Lineas);
public sealed record PaginaPedidos(IReadOnlyList<PedidoResumen> Pedidos, int Pagina, bool HaySiguiente, long? IdBuscado);
