using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using MigaBrava.Datos;

namespace MigaBrava.Servicios;

public record Seleccion(int ProductoId, int? SaborId, int[] Extras, int Cantidad);
public record Linea(Guid Id, Seleccion Seleccion, string Nombre, string Imagen, string Opciones, decimal Unitario)
{
    public decimal Subtotal => Unitario * Seleccion.Cantidad;
    public Detalle Detalle() => new()
    {
        Producto = Nombre, Opciones = Opciones, Unitario = Unitario, Cantidad = Seleccion.Cantidad
    };
}

public class Cesta
{
    public Guid Clave { get; set; } = Guid.NewGuid();
    public List<Linea> Lineas { get; set; } = [];
    public int Cantidad => Lineas.Sum(l => l.Seleccion.Cantidad);
    public decimal Total => Lineas.Sum(l => l.Subtotal);
}

public class Carrito(TiendaDb db, IHttpContextAccessor contexto)
{
    private ISession Sesion => contexto.HttpContext!.Session;
    private Cesta? actual;
    public Cesta Actual => actual ??= Sesion.GetString("cesta") is string json
        ? JsonSerializer.Deserialize<Cesta>(json)! : new Cesta();
    public Guid? Ultimo => Guid.TryParse(Sesion.GetString("ultimo"), out var id) ? id : null;

    private void Guardar()
    {
        Actual.Clave = Guid.NewGuid();
        Sesion.SetString("cesta", JsonSerializer.Serialize(Actual));
    }

    public static Linea? Cotizar(Producto? p, Seleccion s, Guid id)
    {
        if (p is null || !p.Disponible || p.Id != s.ProductoId || s.Cantidad is < 1 or > 20
            || s.Extras.Length > 15 || s.Extras.Distinct().Count() != s.Extras.Length)
            return null;
        var sabores = p.Opciones.Where(o => o.Tipo == TipoOpcion.Sabor).ToList();
        var sabor = sabores.SingleOrDefault(o => o.Id == s.SaborId);
        if ((sabores.Count > 0 || s.SaborId.HasValue) && sabor is null) return null;
        var opciones = p.Opciones.Where(o => o.Tipo == TipoOpcion.Extra && s.Extras.Contains(o.Id))
            .OrderBy(o => o.Id).ToList();
        if (opciones.Count != s.Extras.Length) return null;
        if (sabor is not null) opciones.Insert(0, sabor);
        return new Linea(id, s, p.Nombre, p.Imagen,
            string.Join(", ", opciones.Select(o => o.Nombre)), p.Precio + opciones.Sum(o => o.Precio));
    }

    public async Task<string?> Agregar(Seleccion seleccion)
    {
        var p = await db.Productos.AsNoTracking().Include(p => p.Opciones)
            .SingleOrDefaultAsync(p => p.Id == seleccion.ProductoId);
        var linea = Cotizar(p, seleccion, Guid.NewGuid());
        if (linea is null) return "Revisa la disponibilidad, el sabor y los extras del producto.";
        var anterior = Actual.Lineas.FirstOrDefault(l => l.Seleccion.ProductoId == seleccion.ProductoId
            && l.Seleccion.SaborId == seleccion.SaborId && l.Seleccion.Extras.SequenceEqual(seleccion.Extras));
        if (anterior != null)
        {
            var cantidad = anterior.Seleccion.Cantidad + seleccion.Cantidad;
            if (cantidad > 20) return "Puedes pedir hasta 20 unidades de cada combinación.";
            linea = linea with { Id = anterior.Id, Seleccion = seleccion with { Cantidad = cantidad } };
            Actual.Lineas[Actual.Lineas.IndexOf(anterior)] = linea;
        }
        else if (Actual.Lineas.Count >= 30) return "El pedido admite hasta 30 combinaciones.";
        else Actual.Lineas.Add(linea);
        Guardar();
        return null;
    }

    public bool Cambiar(Guid id, int cantidad)
    {
        var linea = Actual.Lineas.FirstOrDefault(l => l.Id == id);
        if (linea is null || cantidad is < 0 or > 20) return false;
        if (cantidad == 0) Actual.Lineas.Remove(linea);
        else Actual.Lineas[Actual.Lineas.IndexOf(linea)] = linea with
            { Seleccion = linea.Seleccion with { Cantidad = cantidad } };
        Guardar();
        return true;
    }

    // Se vuelve a consultar el catálogo al confirmar, dentro de la transacción del pedido.
    public async Task<bool> ActualizarPrecios()
    {
        var ids = Actual.Lineas.Select(l => l.Seleccion.ProductoId).Distinct().ToArray();
        var productos = await db.Productos.AsNoTracking().Where(p => ids.Contains(p.Id))
            .Include(p => p.Opciones).ToDictionaryAsync(p => p.Id);
        var revisadas = new List<Linea>();
        foreach (var linea in Actual.Lineas)
        {
            var nueva = Cotizar(productos.GetValueOrDefault(linea.Seleccion.ProductoId), linea.Seleccion, linea.Id);
            if (nueva != null) revisadas.Add(nueva);
        }
        if (revisadas.SequenceEqual(Actual.Lineas)) return false;
        Actual.Lineas = revisadas;
        Guardar();
        return true;
    }

    public void Vaciar()
    {
        actual = new Cesta();
        Sesion.Remove("cesta");
    }

    public void Completado(Guid clave)
    {
        Sesion.SetString("ultimo", clave.ToString());
        Vaciar();
    }
}
