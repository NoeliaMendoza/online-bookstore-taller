namespace OnlineBookstore.Services;

public sealed class NotificadorConsola(ILogger<NotificadorConsola> logger) : INotificadorCompra
{
    public Task EnviarConfirmacionAsync(CompraConfirmada compra)
    {
        logger.LogInformation(
            "Notificador de consola: compra confirmada para el cliente {ClienteId}, pedido {PedidoId}, libro {LibroId}, cantidad {Cantidad}",
            compra.ClienteId, compra.PedidoId, compra.LibroId, compra.Cantidad);
        return Task.CompletedTask;
    }
}
