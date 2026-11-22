using Microsoft.AspNetCore.Mvc;
using OnlineBookstore.Data;

namespace OnlineBookstore.Controllers;

public sealed class PedidosController(PedidosPostgres pedidos) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(int pagina, long? pedidoId, CancellationToken cancellationToken)
    {
        return View(await pedidos.ListarAsync(pagina, pedidoId, cancellationToken));
    }

    [HttpGet]
    public async Task<IActionResult> Detalle(long id, CancellationToken cancellationToken)
    {
        var detalle = await pedidos.DetalleAsync(id, cancellationToken);
        return detalle is null ? NotFound() : View(detalle);
    }
}
