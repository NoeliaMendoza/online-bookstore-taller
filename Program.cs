using Microsoft.AspNetCore.Mvc;
using Npgsql;
using OnlineBookstore.Infraestructura;
using OnlineBookstore.Data;
using OnlineBookstore.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews().ConfigureApiBehaviorOptions(opciones =>
{
    opciones.SuppressMapClientErrors = true;
    opciones.InvalidModelStateResponseFactory = _ => new BadRequestResult();
});

var connectionString = builder.Configuration.GetConnectionString("Bookstore")
    ?? throw new InvalidOperationException("Falta configurar ConnectionStrings:Bookstore.");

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
// El estado del circuito se comparte entre solicitudes de esta instancia de la aplicación.
builder.Services.AddSingleton<CircuitoNotificaciones>();
// Ambos canales implementan el mismo contrato que utiliza el observador.
switch (builder.Configuration["Notificaciones:Canal"] ?? "Adapter")
{
    case "Adapter":
        builder.Services.AddScoped<INotificadorCompra, NotificacionAdapter>();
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

app.UseAuthorization();

app.MapStaticAssets();
app.MapControllers();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Libros}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
