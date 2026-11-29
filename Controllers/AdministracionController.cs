using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OnlineBookstore.Data;
using OnlineBookstore.Infraestructura;

namespace OnlineBookstore.Controllers;

[Authorize(Roles = AdministracionCuentas.Rol)]
public sealed class AdministracionController(PedidosPostgres pedidos) : Controller
{
    [HttpGet]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var recientes = await pedidos.ListarAsync(1, null, cancellationToken);
        return View(recientes.Pedidos);
    }
}
