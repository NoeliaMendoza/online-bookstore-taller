namespace OnlineBookstore.Services;

public sealed class NotificacionAdapter(
    ProveedorMensajesSimulado proveedor, CircuitoNotificaciones circuito, ILogger<NotificacionAdapter> logger) : INotificadorCompra
{
    public Task EnviarConfirmacionAsync(CompraConfirmada compra)
    {
        var destinatario = $"cliente-{compra.ClienteId}";
        var asunto = $"Confirmación del pedido #{compra.PedidoId}";
        var mensaje = $"Se confirmaron {compra.Cantidad} unidad(es) del libro #{compra.LibroId}.";
        logger.LogInformation("Adapter convirtió la compra {PedidoId} al formato del proveedor", compra.PedidoId);
        return circuito.EjecutarAsync(() => proveedor.SendMessageAsync(destinatario, asunto, mensaje));
    }
}
