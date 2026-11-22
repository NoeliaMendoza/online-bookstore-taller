using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Npgsql;
using OnlineBookstore.Data;
using OnlineBookstore.Models;
using OnlineBookstore.Services;

namespace OnlineBookstore.Controllers;

public sealed class ComprasController(
    ClientesPostgres clientes, ICatalogoLibros catalogo, ICompraService compras,
    IWebHostEnvironment ambiente, ILogger<ComprasController> logger) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        return await MostrarFormularioAsync(new CompraFormulario(), cancellationToken);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(CompraFormulario formulario, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return await MostrarFormularioAsync(formulario, cancellationToken);
        }

        try
        {
            var id = await compras.ComprarAsync(formulario.ClienteId!.Value, formulario.LibroId!.Value,
                formulario.Cantidad, ambiente.IsDevelopment() && formulario.SimularFallo, cancellationToken);
            TempData["MensajeCompra"] = $"Pedido #{id} confirmado. COMMIT exitoso.";
            TempData["PedidoConfirmadoId"] = id.ToString();
            return RedirectToAction(nameof(Index));
        }
        catch (CompraRechazadaException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
        }
        catch (NpgsqlException ex)
        {
            logger.LogError(ex, "Error de PostgreSQL al registrar la compra");
            return StatusCode(StatusCodes.Status503ServiceUnavailable,
                "No se pudo verificar el resultado de la compra. Consulta los pedidos antes de reintentar.");
        }

        return await MostrarFormularioAsync(formulario, cancellationToken);
    }

    private async Task<IActionResult> MostrarFormularioAsync(
        CompraFormulario formulario, CancellationToken cancellationToken)
    {
        ViewBag.Clientes = await clientes.ListarAsync(cancellationToken);
        var libros = await catalogo.ListarAsync(cancellationToken);
        ViewBag.DatosLibros = libros.ToDictionary(libro => libro.Id, libro => new { libro.Precio, libro.Stock });
        ViewBag.Libros = libros
            .Select(libro => new SelectListItem(
                $"{libro.Titulo} (#{libro.Id}, stock {libro.Stock})", libro.Id.ToString()))
            .ToArray();
        ViewBag.PermitirFallo = ambiente.IsDevelopment();
        return View("Index", formulario);
    }
}
