namespace OnlineBookstore.Services;

public sealed class NotificacionAdapter(
    IProveedorMensajes proveedor, CircuitoNotificaciones circuito, ILogger<NotificacionAdapter> logger) : INotificadorCompra
{
    public Task EnviarConfirmacionAsync(CompraConfirmada compra)
    {
        // Adapter traduce el evento de compra a los argumentos del proveedor.
        var destinatario = $"cliente-{compra.ClienteId}";
        var asunto = $"Confirmación del pedido #{compra.PedidoId}";
        var mensaje = $"Se confirmaron {compra.Cantidad} unidad(es) del libro #{compra.LibroId}.";
        logger.LogInformation("Adapter convirtió la compra {PedidoId} al formato del proveedor", compra.PedidoId);
        // La compra ya se confirmó. Se intenta enviar aunque el cliente HTTP se desconecte.
        return EnviarAsync(destinatario, asunto, mensaje, CancellationToken.None);
    }

    public Task EnviarPruebaAsync(CancellationToken cancellationToken) =>
        EnviarAsync("cliente-demo", "Prueba del circuito", "Mensaje de demostración.", cancellationToken);

    private Task EnviarAsync(string destinatario, string asunto, string mensaje, CancellationToken cancellationToken) =>
        circuito.EjecutarAsync(() => proveedor.SendMessageAsync(destinatario, asunto, mensaje, cancellationToken));
}
