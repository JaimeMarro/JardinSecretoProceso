using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MigaBrava.Datos;

namespace MigaBrava.Controllers;

[Authorize(Roles = "Admin"), Route("admin"), ResponseCache(NoStore = true)]
public class AdminController(TiendaDb db) : Controller
{
    [HttpGet("")]
    public async Task<IActionResult> Index(bool historial, int pagina = 1)
    {
        var pedidos = db.Pedidos.AsNoTracking()
            .Where(p => (p.Estado == Estado.Cancelado || p.Estado == Estado.Entregado) == historial);
        var paginas = Math.Max(1, (int)Math.Ceiling(await pedidos.CountAsync() / 20d));
        pagina = Math.Clamp(pagina, 1, paginas);
        ViewBag.Pagina = pagina;
        ViewBag.Paginas = paginas;
        ViewBag.Historial = historial;
        var lista = historial ? pedidos.OrderByDescending(p => p.Id) :
            pedidos.OrderBy(p => p.Programado).ThenBy(p => p.Id);
        return View(await lista.Skip((pagina - 1) * 20).Take(20).Include(p => p.Detalles).ToListAsync());
    }

    [HttpPost("estado/{id:int}")]
    public async Task<IActionResult> Cambiar(int id, Estado estado, Estado anterior)
    {
        var pedido = await db.Pedidos.FindAsync(id);
        if (pedido is null) return NotFound();
        if (!ModelState.IsValid || pedido.Estado != anterior || !pedido.Siguientes.Contains(estado))
            return Volver("El estado cambió. Revisa el pedido antes de continuar.");
        pedido.Estado = estado;
        try { await db.SaveChangesAsync(); }
        catch (DbUpdateConcurrencyException) { return Volver("Otra persona ya actualizó el pedido."); }
        return Volver($"Pedido #{id} · {estado}");
    }

    private IActionResult Volver(string mensaje)
    {
        TempData["Aviso"] = mensaje;
        return Redirect("/admin");
    }
}
