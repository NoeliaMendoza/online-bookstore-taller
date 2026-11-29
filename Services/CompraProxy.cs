

namespace OnlineBookstore.Services;

public sealed class CompraProxy(CompraService servicioReal, ILogger<CompraProxy> logger) : ICompraService
{
    public Task<long> ComprarAsync(long clienteId, long libroId, int cantidad, bool simularFallo,
        CancellationToken cancellationToken)
    {
        // El Proxy registra el intento antes de delegar, incluso si termina en ROLLBACK.
        logger.LogInformation(
            "Proxy interceptó intento de compra a las {FechaUtc:O}. Cliente {ClienteId}, libro {LibroId}, cantidad {Cantidad}",
            DateTimeOffset.UtcNow, clienteId, libroId, cantidad);

        return servicioReal.ComprarAsync(clienteId, libroId, cantidad, simularFallo, cancellationToken);
    }
}
