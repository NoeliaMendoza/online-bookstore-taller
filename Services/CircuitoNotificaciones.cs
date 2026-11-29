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
        // Se reserva bajo el mismo bloqueo la única llamada de prueba en HALF-OPEN.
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
            // Se llama al proveedor fuera del bloqueo para permitir otras solicitudes.
            await enviar();
        }
        catch (FalloProveedorException)
        {
            lock (bloqueo)
            {
                // Una respuesta iniciada antes de un cambio de estado no altera el actual.
                if (intento == generacion && (estado == "HALF-OPEN" || ++fallos >= Umbral))
                {
                    reintentarDesde = reloj.GetUtcNow() + Espera;
                    CambiarEstado("OPEN");
                }
            }

            throw;
        }
        catch
        {
            // Una prueba cancelada o interrumpida libera el turno sin contar un fallo del proveedor.
            lock (bloqueo)
            {
                if (intento == generacion && estado == "HALF-OPEN")
                {
                    CambiarEstado("OPEN");
                }
            }

            throw;
        }

        lock (bloqueo)
        {
            if (intento == generacion)
            {
                // Un envío exitoso interrumpe la racha de fallos consecutivos.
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
