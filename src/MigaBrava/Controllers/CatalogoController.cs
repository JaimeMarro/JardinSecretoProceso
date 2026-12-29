using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MigaBrava.Datos;
using MigaBrava.Servicios;

namespace MigaBrava.Controllers;

public class Edicion
{
    public int Id { get; set; }
    public string? Version { get; set; }
    [Required(ErrorMessage = "Indica un nombre."), MaxLength(80, ErrorMessage = "El nombre admite hasta 80 caracteres.")]
    public string Nombre { get; set; } = "";
    [Required(ErrorMessage = "Describe el producto."), MaxLength(300, ErrorMessage = "La descripción admite hasta 300 caracteres.")]
    public string Descripcion { get; set; } = "";
    public decimal Precio { get; set; }
    public int CategoriaId { get; set; }
    public bool Disponible { get; set; } = true;
    public IFormFile? Archivo { get; set; }
    public List<Categoria> Categorias { get; set; } = [];
    public Producto? Original { get; set; }
}

[Authorize(Roles = "Admin"), Route("admin"), ResponseCache(NoStore = true)]
public class CatalogoController(TiendaDb db) : Controller
{
    private const string Ruta = "/admin/catalogo";
    private static string Ficha(int id) => $"/admin/producto/{id}";
    private static bool PrecioValido(decimal valor) => valor >= 0 && valor <= 99999 && decimal.Round(valor, 2) == valor;

    [HttpGet("catalogo")]
    public async Task<IActionResult> Index() =>
        View(await db.Categorias.AsNoTracking().OrderBy(c => c.Id).Include(c => c.Productos.OrderBy(p => p.Id))
            .ThenInclude(p => p.Opciones).ToListAsync());

    [HttpPost("categoria")]
    public async Task<IActionResult> Categoria(int id, string? nombre, string? descripcion)
    {
        nombre = nombre?.Trim();
        if (!ModelState.IsValid || string.IsNullOrEmpty(nombre) || nombre.Length > 50 || descripcion?.Length > 200)
            return Aviso("Revisa el nombre y la descripción de la categoría.");
        var categoria = id == 0 ? new Categoria() : await db.Categorias.FindAsync(id);
        if (categoria is null) return NotFound();
        categoria.Nombre = nombre;
        categoria.Descripcion = descripcion?.Trim();
        if (id == 0) db.Add(categoria);
        return await Guardar("Categoría guardada.", "Revisa si ya existe una categoría con ese nombre.");
    }

    [HttpPost("categoria/{id:int}/eliminar")]
    public async Task<IActionResult> BorrarCategoria(int id)
    {
        var c = await db.Categorias.FindAsync(id);
        if (c is null) return NotFound();
        if (await db.Productos.AnyAsync(p => p.CategoriaId == id))
            return Aviso("Mueve o elimina los productos antes de borrar la categoría.");
        db.Remove(c);
        return await Guardar("Categoría eliminada.", "La categoría tiene productos asociados.");
    }

    [HttpGet("producto/{id:int?}")]
    public async Task<IActionResult> Producto(int id)
    {
        var p = id == 0 ? null : await db.Productos.AsNoTracking().Include(p => p.Opciones)
            .SingleOrDefaultAsync(p => p.Id == id);
        if (id != 0 && p == null) return NotFound();
        var datos = p == null ? new Edicion() : new Edicion
        {
            Id = p.Id, Version = Convert.ToBase64String(p.Version), Nombre = p.Nombre,
            Descripcion = p.Descripcion, Precio = p.Precio, CategoriaId = p.CategoriaId, Disponible = p.Disponible
        };
        return await Formulario(datos, p);
    }

    private async Task<IActionResult> Formulario(Edicion datos, Producto? p)
    {
        datos.Categorias = await db.Categorias.AsNoTracking().OrderBy(c => c.Nombre).ToListAsync();
        datos.Original = p;
        return View("Producto", datos);
    }

    [HttpPost("producto"), RequestSizeLimit(2400000)]
    public async Task<IActionResult> Editar([Bind("Id,Version,Nombre,Descripcion,Precio,CategoriaId,Disponible,Archivo")] Edicion datos)
    {
        var p = datos.Id == 0 ? new Producto() :
            await db.Productos.Include(p => p.Opciones).Include(p => p.Foto).SingleOrDefaultAsync(p => p.Id == datos.Id);
        if (p == null) return NotFound();
        if (datos.Id != 0 && datos.Version != Convert.ToBase64String(p.Version))
            return Aviso("El producto cambió. Vuelve a abrirlo antes de editar.", Ficha(p.Id));
        if (datos.Precio <= 0 || !PrecioValido(datos.Precio))
            ModelState.AddModelError("Precio", "Indica un precio entre $0.01 y $99,999 con dos decimales como máximo.");
        if (!await db.Categorias.AnyAsync(c => c.Id == datos.CategoriaId))
            ModelState.AddModelError("CategoriaId", "Selecciona una categoría existente.");
        var imagen = datos.Archivo != null ? Imagen.Convertir(datos.Archivo) : null;
        if (datos.Archivo != null && imagen == null)
            ModelState.AddModelError("Archivo", "Usa JPG, PNG o WebP válido de hasta 2 MB, 4096 px por lado y 12 megapíxeles.");
        if (!ModelState.IsValid) return await Formulario(datos, datos.Id == 0 ? null : p);
        p.Nombre = datos.Nombre.Trim();
        p.Descripcion = datos.Descripcion.Trim();
        p.Precio = datos.Precio;
        p.Disponible = datos.Disponible;
        p.CategoriaId = datos.CategoriaId;
        if (datos.Id == 0) db.Add(p);
        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            await db.SaveChangesAsync();
            if (imagen != null)
            {
                p.Foto ??= new Foto();
                p.Foto.Datos = imagen;
                p.Imagen = $"/fotos/producto/{p.Id}?v={Guid.NewGuid():N}";
                await db.SaveChangesAsync();
            }
            await tx.CommitAsync();
        }
        catch (DbUpdateConcurrencyException) { return Aviso("El producto cambió. Revisa la ficha actual."); }
        return Aviso("Producto guardado.", Ficha(p.Id));
    }

    [HttpPost("producto/{id:int}/eliminar")]
    public async Task<IActionResult> Borrar(int id)
    {
        var p = await db.Productos.FindAsync(id);
        if (p == null) return NotFound();
        db.Remove(p);
        return await Guardar("Producto eliminado.", "No se pudo eliminar el producto.");
    }

    [HttpPost("producto/{productoId:int}/opcion")]
    public async Task<IActionResult> Opcion(int productoId, int id, string? nombre, TipoOpcion tipo, decimal precio)
    {
        var ruta = Ficha(productoId);
        nombre = nombre?.Trim();
        if (!ModelState.IsValid || !Enum.IsDefined(tipo) || string.IsNullOrEmpty(nombre)
            || nombre.Length > 60 || !PrecioValido(precio))
            return Aviso("Revisa el nombre, el tipo y el precio de la opción.", ruta);
        if (!await db.Productos.AnyAsync(p => p.Id == productoId)) return NotFound();
        var opcion = id == 0 ? new Opcion { ProductoId = productoId } : await db.Opciones.FindAsync(id);
        if (opcion == null || opcion.ProductoId != productoId) return NotFound();
        opcion.Nombre = nombre;
        opcion.Precio = precio;
        opcion.Tipo = tipo;
        if (id == 0) db.Add(opcion);
        return await Guardar("Opción guardada.", "Comprueba que la opción no esté repetida.", ruta);
    }

    [HttpPost("opcion/{id:int}/eliminar")]
    public async Task<IActionResult> BorrarOpcion(int id)
    {
        var opcion = await db.Opciones.FindAsync(id);
        if (opcion == null) return NotFound();
        db.Remove(opcion);
        return await Guardar("Opción eliminada.", "La opción ya cambió.", Ficha(opcion.ProductoId));
    }

    private async Task<IActionResult> Guardar(string mensaje, string error, string ruta = Ruta)
    {
        try { await db.SaveChangesAsync(); }
        catch (DbUpdateException) { return Aviso(error, ruta); }
        return Aviso(mensaje, ruta);
    }

    private IActionResult Aviso(string mensaje, string ruta = Ruta)
    {
        TempData["Aviso"] = mensaje;
        return Redirect(ruta);
    }
}
