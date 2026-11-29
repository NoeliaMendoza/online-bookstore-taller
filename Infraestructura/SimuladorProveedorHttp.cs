namespace OnlineBookstore.Infraestructura;

/// <summary>Simula el proveedor como proceso HTTP independiente, con controles para el laboratorio.</summary>
public static class SimuladorProveedorHttp
{
    public static void AgregarRutas(WebApplication app)
    {
        var modo = "normal";
        var recibidas = 0;

        app.MapGet("/estado", () => new { modo = Volatile.Read(ref modo), recibidas = Volatile.Read(ref recibidas) });

        app.MapPut("/modo/{nuevo}", (string nuevo) =>
        {
            if (nuevo is not ("normal" or "invalido" or "lento" or "caido"))
            {
                return Results.BadRequest();
            }

            Volatile.Write(ref modo, nuevo);
            return Results.NoContent();
        });

        app.MapPost("/messages", async (MensajeProveedor mensaje, CancellationToken cancellationToken) =>
        {
            var actual = Volatile.Read(ref modo);
            var numero = Interlocked.Increment(ref recibidas);
            app.Logger.LogInformation("Proveedor HTTP recibió llamada {Numero} en modo {Modo}", numero, actual);

            if (actual == "caido")
            {
                return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
            }

            if (actual == "invalido")
            {
                return Results.Content("{", "application/json");
            }

            if (actual == "lento")
            {
                await Task.Delay(TimeSpan.FromSeconds(5), cancellationToken);
            }

            app.Logger.LogInformation("Proveedor HTTP aceptó el mensaje para {Destinatario}: {Asunto}",
                mensaje.Recipient, mensaje.Subject);
            return Results.Ok(new ConfirmacionProveedor(true));
        });
    }
}
