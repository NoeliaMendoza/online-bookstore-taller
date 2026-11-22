namespace OnlineBookstore.Services;

public sealed class AuditoriaCompra(ILogger<AuditoriaCompra> logger) : IObservadorCompra
{
    public Task NotificarAsync(CompraConfirmada compra)
    {
        logger.LogInformation(
            "Observer Auditoría: pedido {PedidoId}, cliente {ClienteId}, libro {LibroId}, cantidad {Cantidad}",
            compra.PedidoId, compra.ClienteId, compra.LibroId, compra.Cantidad);
        return Task.CompletedTask;
    }
}
