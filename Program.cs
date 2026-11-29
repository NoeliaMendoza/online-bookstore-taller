using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using OnlineBookstore.Infraestructura;
using OnlineBookstore.Data;
using OnlineBookstore.Services;

var ejecutarSimulador = args.Length > 0 && args[0] == "--simulador-proveedor";
var asignarAdministrador = args.Length > 0 && args[0] == "--asignar-administrador";
if (asignarAdministrador && (args.Length != 2 || string.IsNullOrWhiteSpace(args[1])))
{
    Console.Error.WriteLine("Indica el correo de una cuenta registrada después de --asignar-administrador.");
    Environment.ExitCode = 1;
    return;
}

var builder = WebApplication.CreateBuilder(ejecutarSimulador ? args[1..] :
    asignarAdministrador ? Array.Empty<string>() : args);

if (ejecutarSimulador)
{
    builder.WebHost.UseUrls(builder.Configuration["urls"] ?? "http://127.0.0.1:5071");
    var simulador = builder.Build();
    SimuladorProveedorHttp.AgregarRutas(simulador);
    simulador.Run();
    return;
}

// Add services to the container.
builder.Services.AddControllersWithViews().ConfigureApiBehaviorOptions(opciones =>
{
    opciones.SuppressMapClientErrors = true;
    opciones.InvalidModelStateResponseFactory = _ => new BadRequestResult();
});

if (builder.Environment.IsDevelopment())
{
    builder.Services.AddAuthentication()
        .AddScheme<AuthenticationSchemeOptions, AutenticacionLaboratorio>(AutenticacionLaboratorio.Esquema, _ => { });
    builder.Services.AddAuthorizationBuilder().AddPolicy(AutenticacionLaboratorio.Politica, politica => politica
        .AddAuthenticationSchemes(AutenticacionLaboratorio.Esquema)
        .RequireAuthenticatedUser()
        .RequireRole(AutenticacionLaboratorio.RolAdministrador));
}

var connectionString = builder.Configuration.GetConnectionString("Bookstore")
    ?? throw new InvalidOperationException("Falta configurar ConnectionStrings:Bookstore.");

builder.Services.AddRazorPages();
builder.Services.AddDbContext<IdentidadDbContext>(options => options.UseNpgsql(connectionString));
builder.Services.AddDefaultIdentity<IdentityUser>(options => options.SignIn.RequireConfirmedAccount = false)
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<IdentidadDbContext>();

builder.Services.AddSingleton(_ => NpgsqlDataSource.Create(connectionString));
builder.Services.AddScoped<ICatalogoLibros, CatalogoLibrosPostgres>();
builder.Services.AddScoped<IEdicionLibros, CatalogoLibrosPostgres>();
builder.Services.AddScoped<ClientesPostgres>();
builder.Services.AddScoped<PedidosPostgres>();
// La lógica de compra recibe el contrato transaccional y los observadores registrados.
builder.Services.AddScoped<ICompraTransaccional, CompraPostgres>();
builder.Services.AddScoped<IObservadorCompra, AuditoriaCompra>();
builder.Services.AddScoped<IObservadorCompra, NotificacionCompra>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<ProveedorMensajesSimulado>();
var urlProveedor = builder.Configuration["Proveedor:Url"];
var proveedorHttp = !string.IsNullOrWhiteSpace(urlProveedor);
if (proveedorHttp)
{
    var destino = new Uri(urlProveedor!.TrimEnd('/') + "/", UriKind.Absolute);
    builder.Services.AddHttpClient<IProveedorMensajes, ProveedorMensajesHttp>(cliente =>
    {
        cliente.BaseAddress = destino;
        cliente.Timeout = TimeSpan.FromSeconds(2);
    }).ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
}
else
{
    builder.Services.AddSingleton<IProveedorMensajes>(servicios =>
        servicios.GetRequiredService<ProveedorMensajesSimulado>());
}

builder.Services.AddScoped<NotificacionAdapter>();
// El estado del circuito se comparte entre solicitudes de esta instancia de la aplicación.
builder.Services.AddSingleton<CircuitoNotificaciones>();
// Ambos canales implementan el mismo contrato que utiliza el observador.
switch (builder.Configuration["Notificaciones:Canal"] ?? "Adapter")
{
    case "Adapter":
        builder.Services.AddScoped<INotificadorCompra>(servicios => servicios.GetRequiredService<NotificacionAdapter>());
        break;
    case "Consola":
        builder.Services.AddScoped<INotificadorCompra, NotificadorConsola>();
        break;
    default:
        throw new InvalidOperationException("Notificaciones:Canal debe ser Adapter o Consola.");
}
builder.Services.AddScoped<CompraService>();
// El controlador recibe el Proxy como punto de entrada de la compra.
builder.Services.AddScoped<ICompraService, CompraProxy>();

var app = builder.Build();
if (asignarAdministrador)
{
    Environment.ExitCode = await AdministracionCuentas.AsignarRolAsync(app.Services, args[1]);
    await app.DisposeAsync();
    return;
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{

    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseMiddleware<ManejoErroresHttp>();
app.UseStatusCodePages(contexto => ManejoErroresHttp.ResponderEstadoApiAsync(contexto.HttpContext));
app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();
app.MapControllers();
app.MapRazorPages();

if (app.Environment.IsDevelopment())
{
    // Expone un fallo controlado para comprobar la respuesta 500 y el diagnóstico interno.
    app.MapGet("/api/laboratorio/error-inesperado",
        static IResult () => throw new InvalidOperationException("Fallo inesperado de prueba en el laboratorio."));

    app.MapGet("/api/administracion/pedidos", async (
        PedidosPostgres pedidos, HttpContext contexto, CancellationToken cancellationToken) =>
    {
        var pagina = await pedidos.ListarAsync(1, null, cancellationToken);
        contexto.Response.Headers.CacheControl = "no-store";
        return Results.Ok(pagina.Pedidos.Select(pedido => new { pedido.Id, pedido.Estado, pedido.Unidades, pedido.Total }));
    }).RequireAuthorization(AutenticacionLaboratorio.Politica);
}

if (app.Environment.IsDevelopment() && proveedorHttp)
{
    app.MapPost("/api/notificaciones/prueba", async (NotificacionAdapter adapter, CancellationToken cancellationToken) =>
    {
        await adapter.EnviarPruebaAsync(cancellationToken);
        return Results.Ok(new { aceptado = true });
    });
}

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Libros}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
