namespace OnlineBookstore.Services;

public interface ICompraService
{
    Task<long> ComprarAsync(long clienteId, long libroId, int cantidad, bool simularFallo,
        CancellationToken cancellationToken);
}

public sealed class CompraRechazadaException(string mensaje) : Exception(mensaje);
