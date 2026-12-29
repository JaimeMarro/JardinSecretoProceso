using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MigaBrava.Datos;

namespace MigaBrava.Controllers;

[ResponseCache(NoStore = true)]
public class CartaController(TiendaDb db) : Controller
{
    [HttpGet("/")]
    [HttpGet("/ProductosClientes")]
    [HttpGet("/ProductosClientes/Index")]
    [HttpGet("/Home/Index")]
    public async Task<IActionResult> Index()
    {
        var menu = await db.Productos.AsNoTracking().Where(p => p.Disponible)
            .Include(p => p.Categoria).Include(p => p.Opciones)
            .OrderBy(p => p.CategoriaId).ThenBy(p => p.Id).ToListAsync();
        return View(menu);
    }

    [HttpGet("/fotos/producto/{id:int}")]
    public async Task<IActionResult> Foto(int id)
    {
        var foto = await db.Fotos.AsNoTracking().SingleOrDefaultAsync(f => f.ProductoId == id);
        return foto is null ? NotFound() : File(foto.Datos, "image/webp");
    }

    [Route("/error"), IgnoreAntiforgeryToken]
    public IActionResult Error()
    {
        Response.StatusCode = 500;
        return View();
    }
}
