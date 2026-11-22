using Microsoft.AspNetCore.Mvc;
using OnlineBookstore.Data;
using OnlineBookstore.Models;

namespace OnlineBookstore.Controllers;

public sealed class LibrosController(ICatalogoLibros catalogo, IEdicionLibros edicion) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(long pagina, string? q, CancellationToken cancellationToken)
    {
        return View(await catalogo.ListarPaginaAsync(pagina, q, cancellationToken));
    }

    [HttpGet]
    public IActionResult Crear() => View(new LibroNuevoFormulario { Stock = 0 });

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Crear(LibroNuevoFormulario libro, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(libro);
        }

        var id = await edicion.CrearAsync(libro, cancellationToken);
        TempData["Mensaje"] = "Libro registrado.";
        return RedirectToAction(nameof(Index), new { q = id });
    }

    [HttpGet]
    public async Task<IActionResult> Editar(long id, CancellationToken cancellationToken)
    {
        var libro = await edicion.BuscarAsync(id, cancellationToken);
        return libro is null ? NotFound() : View(libro);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Editar(long id, LibroFormulario libro, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(libro);
        }

        if (!await edicion.ActualizarAsync(id, libro, cancellationToken))
        {
            return NotFound();
        }

        TempData["Mensaje"] = "Libro actualizado.";
        return RedirectToAction(nameof(Index), new { q = id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Desactivar(long id, long pagina, string? q, CancellationToken cancellationToken)
    {
        if (!await edicion.DesactivarAsync(id, cancellationToken))
        {
            return NotFound();
        }

        TempData["Mensaje"] = "Libro desactivado.";
        return RedirectToAction(nameof(Index), new { pagina, q });
    }
}
