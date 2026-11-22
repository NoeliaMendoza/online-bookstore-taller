namespace OnlineBookstore.Services;

public sealed class CompraService(
    ICompraTransaccional transaccion,
    IEnumerable<IObservadorCompra> observadores,
    ILogger<CompraService> logger) : ICompraService
{
    public async Task<long> ComprarAsync(long clienteId, long libroId, int cantidad, bool simularFallo,
        CancellationToken cancellationToken)
    {
        var pedidoId = await transaccion.ComprarAsync(clienteId, libroId, cantidad, simularFallo, cancellationToken);
        var compra = new CompraConfirmada(pedidoId, clienteId, libroId, cantidad);

        foreach (var observador in observadores)
        {
            try
            {
                await observador.NotificarAsync(compra);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "El observador {Observador} falló después de confirmar el pedido {PedidoId}",
                    observador.GetType().Name, pedidoId);
            }
        }

        return pedidoId;
    }
}
