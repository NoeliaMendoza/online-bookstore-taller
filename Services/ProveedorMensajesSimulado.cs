namespace OnlineBookstore.Services;

public sealed class ProveedorMensajesSimulado(ILogger<ProveedorMensajesSimulado> logger) : IProveedorMensajes
{
    private volatile bool fallando;

    public bool Fallando
    {
        get => fallando;
        set => fallando = value;
    }

    public Task SendMessageAsync(string recipient, string subject, string body, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (fallando)
        {
            logger.LogWarning("Proveedor simulado: fallo al enviar a {Destinatario}", recipient);
            throw new ProveedorNoDisponibleException();
        }

        logger.LogInformation(
            "Proveedor simulado recibió destinatario {Destinatario}, asunto {Asunto} y mensaje {Mensaje}",
            recipient, subject, body);
        return Task.CompletedTask;
    }
}
