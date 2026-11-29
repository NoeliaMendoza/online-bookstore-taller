using Microsoft.AspNetCore.Mvc;
using OnlineBookstore.Data;
using OnlineBookstore.Models;
using OnlineBookstore.Services;

namespace OnlineBookstore.Controllers;

[ApiController]
[Route("api/compras")]
public sealed class ComprasApiController(
    ICompraService compras, PedidosPostgres pedidos, IWebHostEnvironment ambiente) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Crear(CrearCompraApi solicitud, CancellationToken cancellationToken)
    {
        if (solicitud.SimularFallo && !ambiente.IsDevelopment())
        {
            return BadRequest();
        }

        var id = await compras.ComprarAsync(solicitud.ClienteId!.Value, solicitud.LibroId!.Value,
            solicitud.Cantidad!.Value, solicitud.SimularFallo, cancellationToken);

        return CreatedAtAction(nameof(Consultar), new { id }, new { pedidoId = id });
    }

    [HttpGet("{id:long}")]
    public async Task<IActionResult> Consultar(long id, CancellationToken cancellationToken)
    {
        var detalle = await pedidos.DetalleAsync(id, cancellationToken);
        if (detalle is null)
        {
            return NotFound();
        }

        var pedido = detalle.Pedido;
        return Ok(new { pedidoId = pedido.Id, pedido.Estado, pedido.Unidades, pedido.Total });
    }
}
