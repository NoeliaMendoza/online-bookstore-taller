namespace OnlineBookstore.Services;

public sealed record CompraConfirmada(long PedidoId, long ClienteId, long LibroId, int Cantidad);

public interface IObservadorCompra
{
    Task NotificarAsync(CompraConfirmada compra);
}
