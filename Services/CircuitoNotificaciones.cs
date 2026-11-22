namespace OnlineBookstore.Services;

public sealed class CircuitoNotificaciones(TimeProvider reloj, ILogger<CircuitoNotificaciones> logger)
{
    private const int Umbral = 3;
    private static readonly TimeSpan Espera = TimeSpan.FromSeconds(10);
    private readonly object bloqueo = new();
    private string estado = "CLOSED";
    private int fallos;
    private long generacion;
    private DateTimeOffset reintentarDesde;

    public string Estado
    {
        get { lock (bloqueo) { return estado; } }
    }

    public async Task EjecutarAsync(Func<Task> enviar)
    {
        long intento;
        lock (bloqueo)
        {
            if (estado == "HALF-OPEN" || (estado == "OPEN" && reloj.GetUtcNow() < reintentarDesde))
            {
                logger.LogInformation("Circuit Breaker {Estado}: llamada bloqueada antes del proveedor", estado);
                throw new CircuitoAbiertoException(estado);
            }

            if (estado == "OPEN")
            {
                CambiarEstado("HALF-OPEN");
            }

            intento = generacion;
        }

        try
        {
            await enviar();
        }
        catch (ProveedorNoDisponibleException)
        {
            lock (bloqueo)
            {
                if (intento == generacion && (estado == "HALF-OPEN" || ++fallos >= Umbral))
                {
                    reintentarDesde = reloj.GetUtcNow() + Espera;
                    CambiarEstado("OPEN");
                }
            }

            throw;
        }

        lock (bloqueo)
        {
            if (intento == generacion)
            {
                fallos = 0;
                if (estado == "HALF-OPEN")
                {
                    CambiarEstado("CLOSED");
                }
            }
        }
    }

    private void CambiarEstado(string nuevoEstado)
    {
        logger.LogInformation("Circuit Breaker: {EstadoAnterior} → {EstadoNuevo}", estado, nuevoEstado);
        estado = nuevoEstado;
        generacion++;
    }
}

public sealed class CircuitoAbiertoException(string estado)
    : Exception($"Circuit Breaker {estado}: llamada bloqueada sin contactar al proveedor.");
