using Microsoft.AspNetCore.Mvc;
using OnlineBookstore.Services;

namespace OnlineBookstore.Controllers;

public sealed class DemoCircuitoController(
    IWebHostEnvironment ambiente,
    ProveedorMensajesSimulado proveedor,
    CircuitoNotificaciones circuito) : Controller
{
    [HttpGet]
    public IActionResult Index()
    {
        if (!ambiente.IsDevelopment())
        {
            return NotFound();
        }

        ViewBag.Estado = circuito.Estado;
        ViewBag.Fallando = proveedor.Fallando;
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Configurar(bool fallando)
    {
        if (!ambiente.IsDevelopment())
        {
            return NotFound();
        }

        proveedor.Fallando = fallando;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Probar()
    {
        if (!ambiente.IsDevelopment())
        {
            return NotFound();
        }

        try
        {
            await circuito.EjecutarAsync(() => proveedor.SendMessageAsync(
                "cliente-demo", "Prueba del circuito", "Mensaje de demostración."));
            TempData["ResultadoCircuito"] = "El proveedor recibió el mensaje de prueba.";
        }
        catch (Exception ex) when (ex is CircuitoAbiertoException or ProveedorNoDisponibleException)
        {
            TempData["ResultadoCircuito"] = ex.Message;
        }

        return RedirectToAction(nameof(Index));
    }
}
