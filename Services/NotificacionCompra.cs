namespace OnlineBookstore.Services;

public sealed class NotificacionCompra(
    INotificadorCompra notificador, ILogger<NotificacionCompra> logger) : IObservadorCompra
{
    public async Task NotificarAsync(CompraConfirmada compra)
    {
        await notificador.EnviarConfirmacionAsync(compra);
        logger.LogInformation("Observer Notificación: confirmación enviada para el pedido {PedidoId}", compra.PedidoId);
    }
}
