namespace OnlineBookstore.Services;

public interface IProveedorMensajes
{
    Task SendMessageAsync(string recipient, string subject, string body, CancellationToken cancellationToken);
}

public abstract class FalloProveedorException(string mensaje, Exception? causa = null) : Exception(mensaje, causa);

public sealed class ProveedorNoDisponibleException(Exception? causa = null)
    : FalloProveedorException("El proveedor de notificaciones no está disponible.", causa);

public sealed class ProveedorRespuestaInvalidaException(Exception? causa = null)
    : FalloProveedorException("El proveedor devolvió una respuesta inválida.", causa);

public sealed class ProveedorTiempoAgotadoException(Exception causa)
    : FalloProveedorException("El proveedor no respondió dentro del tiempo límite.", causa);
