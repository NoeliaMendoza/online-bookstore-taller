using Npgsql;
using OnlineBookstore.Services;

namespace OnlineBookstore.Infraestructura;

/// <summary>Traduce fallos del sistema a respuestas públicas y registra su diagnóstico.</summary>
public sealed class ManejoErroresHttp(RequestDelegate next, ILogger<ManejoErroresHttp> logger)
{
    public async Task InvokeAsync(HttpContext contexto)
    {
        try
        {
            await next(contexto);
        }
        catch (OperationCanceledException) when (contexto.RequestAborted.IsCancellationRequested)
        {
            // El cliente cerró la conexión y ya no puede recibir la respuesta.
        }
        catch (Exception ex) when (!contexto.Response.HasStarted)
        {
            var error = Clasificar(ex);
            Registrar(logger, contexto, error, ex);
            contexto.Response.Clear();
            if (EsApi(contexto))
            {
                await EscribirJsonAsync(contexto, error);
                return;
            }

            contexto.Response.StatusCode = error.Status;
            contexto.Response.ContentType = "text/plain; charset=utf-8";
            await contexto.Response.WriteAsync(
                $"{error.Message} Referencia {contexto.TraceIdentifier}.", contexto.RequestAborted);
        }
    }

    public static async Task ResponderEstadoApiAsync(HttpContext contexto)
    {
        if (!EsApi(contexto))
        {
            return;
        }

        var estado = contexto.Response.StatusCode;
        var error = estado switch
        {
            400 => new Error(400, "VALIDATION_ERROR", "Revisa los campos de la solicitud."),
            401 => new Error(401, "AUTHENTICATION_REQUIRED", "Presenta una credencial válida."),
            403 => new Error(403, "ACCESS_DENIED", "Tu credencial no tiene permiso para este recurso."),
            404 => new Error(404, "RESOURCE_NOT_FOUND", "El recurso solicitado no existe."),
            405 => new Error(405, "METHOD_NOT_ALLOWED", "El método HTTP no está permitido para este recurso."),
            415 => new Error(415, "UNSUPPORTED_MEDIA_TYPE", "Envía la solicitud con Content-Type application/json."),
            _ => new Error(estado, $"HTTP_{estado}", "No se pudo procesar la solicitud.")
        };
        var logger = contexto.RequestServices.GetRequiredService<ILogger<ManejoErroresHttp>>();
        Registrar(logger, contexto, error);
        await EscribirJsonAsync(contexto, error);
    }

    private static Error Clasificar(Exception ex) => ex switch
    {
        CompraRechazadaException compra => compra.Motivo switch
        {
            MotivoRechazoCompra.CantidadInvalida => new(400, "VALIDATION_ERROR", "La cantidad debe ser mayor que cero."),
            MotivoRechazoCompra.ClienteInexistente => new(404, "CUSTOMER_NOT_FOUND", "El cliente seleccionado no existe."),
            MotivoRechazoCompra.LibroInexistente => new(404, "BOOK_NOT_FOUND", "El libro seleccionado no existe."),
            MotivoRechazoCompra.LibroInactivo => new(409, "BOOK_UNAVAILABLE", "El libro no está disponible para la compra."),
            MotivoRechazoCompra.StockInsuficiente => new(409, "INSUFFICIENT_STOCK", "El libro no tiene stock suficiente."),
            MotivoRechazoCompra.FalloSimulado => new(500, "TRANSACTION_ROLLED_BACK", "La compra se revirtió antes de confirmarse."),
            _ => new(500, "INTERNAL_ERROR", "Ocurrió un error interno al procesar la solicitud.")
        },
        PostgresException { SqlState: PostgresErrorCodes.UniqueViolation or PostgresErrorCodes.ForeignKeyViolation
            or PostgresErrorCodes.CheckViolation } =>
            new(409, "PERSISTENCE_CONFLICT", "La operación entra en conflicto con los datos almacenados."),
        PostgresException { SqlState: PostgresErrorCodes.SerializationFailure or PostgresErrorCodes.DeadlockDetected } =>
            new(409, "CONCURRENT_WRITE_CONFLICT", "Otra operación modificó los datos al mismo tiempo."),
        ProveedorRespuestaInvalidaException =>
            new(502, "INVALID_PROVIDER_RESPONSE", "El proveedor de notificaciones devolvió una respuesta inválida."),
        ProveedorTiempoAgotadoException =>
            new(504, "PROVIDER_TIMEOUT", "El proveedor de notificaciones no respondió a tiempo."),
        ProveedorNoDisponibleException =>
            new(503, "PROVIDER_UNAVAILABLE", "El proveedor de notificaciones está temporalmente indisponible."),
        CircuitoAbiertoException =>
            new(503, "CIRCUIT_OPEN", "Las llamadas al proveedor están suspendidas temporalmente."),
        ReversionCompraNoConfirmadaException =>
            new(503, "TRANSACTION_ROLLBACK_UNVERIFIED", "No se pudo verificar el resultado de la compra."),
        PostgresException { SqlState: PostgresErrorCodes.AdminShutdown or PostgresErrorCodes.CrashShutdown
            or PostgresErrorCodes.CannotConnectNow } =>
            new(503, "DATABASE_UNAVAILABLE", "La base de datos no está disponible temporalmente."),
        NpgsqlException { IsTransient: true } =>
            new(503, "DATABASE_UNAVAILABLE", "La base de datos no está disponible temporalmente."),
        _ => new(500, "INTERNAL_ERROR", "Ocurrió un error interno al procesar la solicitud.")
    };

    private static bool EsApi(HttpContext contexto) => contexto.Request.Path.StartsWithSegments("/api");

    private static Task EscribirJsonAsync(HttpContext contexto, Error error)
    {
        contexto.Response.StatusCode = error.Status;
        contexto.Response.Headers.CacheControl = "no-store";
        return contexto.Response.WriteAsJsonAsync(new
        {
            status = error.Status,
            code = error.Code,
            message = error.Message,
            requestId = contexto.TraceIdentifier
        }, contexto.RequestAborted);
    }

    private static void Registrar(ILogger logger, HttpContext contexto, Error error, Exception? ex = null)
    {
        var postgres = ex as PostgresException;
        var rechazo = ex as CompraRechazadaException;
        logger.Log(error.Status >= 500 ? LogLevel.Error : LogLevel.Warning,
            error.Code == "INTERNAL_ERROR" ? ex : null,
            "Error HTTP {Status} {Code} en {Metodo} {Ruta} a las {FechaUtc:O}. " +
            "RequestId {RequestId}. Tipo {TipoError}, SQLSTATE {SqlState}, restricción {Restriccion}, pedido {PedidoId}",
            error.Status, error.Code, contexto.Request.Method, contexto.Request.Path, DateTimeOffset.UtcNow,
            contexto.TraceIdentifier, ex?.GetType().Name, postgres?.SqlState, postgres?.ConstraintName, rechazo?.PedidoId);
    }

    private sealed record Error(int Status, string Code, string Message);
}
