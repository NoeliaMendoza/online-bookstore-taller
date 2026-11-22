using Npgsql;
using OnlineBookstore.Data;
using OnlineBookstore.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();

var connectionString = builder.Configuration.GetConnectionString("Bookstore")
    ?? throw new InvalidOperationException("Falta configurar ConnectionStrings:Bookstore.");

builder.Services.AddSingleton(_ => NpgsqlDataSource.Create(connectionString));
builder.Services.AddScoped<ICatalogoLibros, CatalogoLibrosPostgres>();
builder.Services.AddScoped<IEdicionLibros, CatalogoLibrosPostgres>();
builder.Services.AddScoped<ClientesPostgres>();
builder.Services.AddScoped<PedidosPostgres>();
builder.Services.AddScoped<ICompraTransaccional, CompraPostgres>();
builder.Services.AddScoped<IObservadorCompra, AuditoriaCompra>();
builder.Services.AddScoped<IObservadorCompra, NotificacionCompra>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<ProveedorMensajesSimulado>();
builder.Services.AddSingleton<CircuitoNotificaciones>();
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
builder.Services.AddScoped<ICompraService, CompraProxy>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Libros}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
