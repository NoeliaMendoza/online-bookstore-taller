using System.Net.Http.Headers;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace OnlineBookstore.Infraestructura;

/// <summary>Autentica dos identidades de prueba con tokens configurados localmente.</summary>
public sealed class AutenticacionLaboratorio(
    IOptionsMonitor<AuthenticationSchemeOptions> opciones,
    ILoggerFactory logger,
    UrlEncoder codificador,
    IConfiguration configuracion) : AuthenticationHandler<AuthenticationSchemeOptions>(opciones, logger, codificador)
{
    public const string Esquema = "LaboratorioBearer";
    public const string Politica = "AdministrarPedidos";
    public const string RolAdministrador = "Administrador";

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var encabezados = Request.Headers.Authorization;
        if (encabezados.Count == 0)
        {
            return Task.FromResult(AuthenticateResult.NoResult());
        }

        if (encabezados.Count != 1 ||
            !AuthenticationHeaderValue.TryParse(encabezados[0], out var encabezado) ||
            !string.Equals(encabezado.Scheme, "Bearer", StringComparison.OrdinalIgnoreCase) ||
            encabezado.Parameter is not { } token || !EsTokenValido(token))
        {
            return Task.FromResult(AuthenticateResult.Fail("Credencial inválida."));
        }

        var administrador = configuracion["AccesoLaboratorio:TokenAdministrador"];
        var lector = configuracion["AccesoLaboratorio:TokenLector"];
        if (!EsTokenValido(administrador) || !EsTokenValido(lector) || administrador == lector)
        {
            return Task.FromResult(AuthenticateResult.Fail("Credenciales de laboratorio sin configurar."));
        }

        var rol = Coincide(token, administrador!) ? RolAdministrador :
            Coincide(token, lector!) ? "Lector" : null;
        if (rol is null)
        {
            return Task.FromResult(AuthenticateResult.Fail("Credencial inválida."));
        }

        // Los roles los asigna la aplicación según la credencial validada.
        var identidad = new ClaimsIdentity([new Claim(ClaimTypes.Role, rol)], Scheme.Name);
        var ticket = new AuthenticationTicket(new ClaimsPrincipal(identidad), Scheme.Name);
        return Task.FromResult(AuthenticateResult.Success(ticket));
    }

    protected override Task HandleChallengeAsync(AuthenticationProperties properties)
    {
        Response.Headers.WWWAuthenticate = "Bearer";
        return base.HandleChallengeAsync(properties);
    }

    private static bool EsTokenValido(string? valor) =>
        valor is { Length: 64 } && valor.All(Uri.IsHexDigit);

    private static bool Coincide(string recibido, string esperado) =>
        CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(recibido), Encoding.ASCII.GetBytes(esperado));
}
