namespace OnlineBookstore.Services;

public sealed class CompraService(
    ICompraTransaccional transaccion,
    IEnumerable<IObservadorCompra> observadores,
    ILogger<CompraService> logger) : ICompraService
{
    public async Task<long> ComprarAsync(long clienteId, long libroId, int cantidad, bool simularFallo,
        CancellationToken cancellationToken)
    {
        // El contrato transaccional devuelve el ID solo después del COMMIT.
        // Si hay ROLLBACK, la excepción impide publicar CompraConfirmada.
        var pedidoId = await transaccion.ComprarAsync(clienteId, libroId, cantidad, simularFallo, cancellationToken);
        var compra = new CompraConfirmada(pedidoId, clienteId, libroId, cantidad);

        // Observer permite añadir suscriptores mediante inyección de dependencias.
        foreach (var observador in observadores)
        {
            try
            {
                await observador.NotificarAsync(compra);
            }
            catch (Exception ex)
            {
                // El pedido ya está confirmado. Un fallo de envío permite continuar
                // con los demás observadores.
                logger.LogError(ex, "El observador {Observador} falló después de confirmar el pedido {PedidoId}",
                    observador.GetType().Name, pedidoId);
            }
        }

        return pedidoId;
    }
}
