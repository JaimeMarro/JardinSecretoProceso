using System.ComponentModel.DataAnnotations;
using System.Data;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using MigaBrava.Datos;
using MigaBrava.Servicios;

namespace MigaBrava.Controllers;

public class Confirmacion
{
    public Guid Clave { get; set; }
    [Required(ErrorMessage = "Indica tu nombre."), StringLength(80, MinimumLength = 2, ErrorMessage = "Revisa tu nombre.")]
    public string Nombre { get; set; } = "";
    [Required(ErrorMessage = "Falta tu teléfono."), RegularExpression("^[0-9]{8}$", ErrorMessage = "El teléfono debe tener 8 dígitos.")]
    public string Telefono { get; set; } = "";
    [Required(ErrorMessage = "Selecciona una forma de entrega.")]
    public Entrega? Entrega { get; set; }
    [MaxLength(250, ErrorMessage = "La dirección admite hasta 250 caracteres.")]
    public string? Direccion { get; set; }
    [MaxLength(250, ErrorMessage = "La nota admite hasta 250 caracteres.")]
    public string? Nota { get; set; }
    public long Turno { get; set; }
}

[ResponseCache(NoStore = true)]
public class CarritoController(TiendaDb db, Carrito carrito, Horario horario, IConfiguration config) : Controller
{
    [HttpGet("/carrito")]
    public IActionResult Index() => View(carrito.Actual);

    [HttpPost("/carrito/agregar")]
    public async Task<IActionResult> Agregar(int productoId, int? saborId, int[] extras, int cantidad)
    {
        var error = ModelState.IsValid
            ? await carrito.Agregar(new Seleccion(productoId, saborId, extras.Order().ToArray(), cantidad))
            : "Revisa las opciones seleccionadas.";
        if (Request.Headers.Accept.Contains("application/json"))
            return error is null
                ? Json(new { cantidad = carrito.Actual.Cantidad, total = carrito.Actual.Total })
                : BadRequest(new { error });
        if (error != null) TempData["Aviso"] = error;
        return Redirect("/carrito");
    }

    [HttpPost("/carrito/cambiar")]
    public IActionResult Cambiar(Guid id, [FromForm, Required] int? cantidad)
    {
        if (!ModelState.IsValid || cantidad is null || !carrito.Cambiar(id, cantidad.Value))
            TempData["Aviso"] = "Revisa la cantidad seleccionada.";
        return Redirect("/carrito");
    }

    [HttpPost("/carrito/vaciar")]
    public IActionResult Vaciar()
    {
        carrito.Vaciar();
        return Redirect("/carrito");
    }

    [HttpGet("/confirmar")]
    public IActionResult Confirmar() => carrito.Actual.Cantidad == 0 ? Redirect("/carrito")
        : View(new Confirmacion { Clave = carrito.Actual.Clave, Entrega = Entrega.Recoger });

    [HttpPost("/confirmar"), EnableRateLimiting("pedidos")]
    public async Task<IActionResult> Confirmar(Confirmacion datos)
    {
        var cesta = carrito.Actual;
        if (datos.Clave == carrito.Ultimo) return Redirect("/mi-pedido");
        if (cesta.Cantidad == 0 || datos.Clave != cesta.Clave)
        {
            TempData["Aviso"] = "El carrito cambió o la sesión venció. Revisa tu pedido.";
            return Redirect("/carrito");
        }

        if (!horario.Turnos().TryGetValue(datos.Turno, out var turno))
            ModelState.AddModelError(nameof(datos.Turno), "Elige un horario disponible.");
        if (datos.Entrega == Entrega.Domicilio && (datos.Direccion?.Trim().Length ?? 0) < 8)
            ModelState.AddModelError(nameof(datos.Direccion), "Indica una dirección de entrega completa.");
        if (!ModelState.IsValid) return View(datos);

        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        if (await carrito.ActualizarPrecios())
        {
            TempData["Aviso"] = "La carta cambió. Actualizamos los precios y retiramos las opciones agotadas. Revisa el carrito.";
            return Redirect("/carrito");
        }
        var pedido = new Pedido
        {
            Clave = cesta.Clave, Creado = horario.Ahora, Programado = turno, Entrega = datos.Entrega!.Value,
            Nombre = datos.Nombre.Trim(), Telefono = datos.Telefono,
            Direccion = datos.Entrega == Entrega.Domicilio ? datos.Direccion?.Trim() : null,
            Nota = datos.Nota?.Trim(), Total = cesta.Total, Detalles = cesta.Lineas.Select(l => l.Detalle()).ToList()
        };
        db.Pedidos.Add(pedido);
        try
        {
            await db.SaveChangesAsync();
            await tx.CommitAsync();
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
        {
            await tx.RollbackAsync();
            if (!await db.Pedidos.AsNoTracking().AnyAsync(p => p.Clave == cesta.Clave)) throw;
        }
        carrito.Completado(pedido.Clave);
        return Redirect("/mi-pedido");
    }

    [HttpGet("/mi-pedido")]
    public async Task<IActionResult> Recibo()
    {
        if (carrito.Ultimo is not Guid clave) return Redirect("/");
        var pedido = await db.Pedidos.AsNoTracking().Include(p => p.Detalles).SingleOrDefaultAsync(p => p.Clave == clave);
        if (pedido == null) return Redirect("/");
        var numero = config["Tienda:WhatsApp"] ?? "";
        if (Regex.IsMatch(numero, @"\A[1-9][0-9]{7,14}\z") && pedido.Estado != Estado.Cancelado)
        {
            var texto = $"Hola, quisiera consultar el pedido #{pedido.Id} · {pedido.Modalidad} · {Horario.Fecha(pedido.Programado)}\n"
                + string.Join("\n", pedido.Detalles.Select(d => $"{d.Cantidad} × {d.Producto} {d.Opciones}".Trim()))
                + $"\nTotal ${pedido.Total:0.00}";
            ViewBag.WhatsApp = $"https://wa.me/{numero}?text={Uri.EscapeDataString(texto)}";
        }
        return View(pedido);
    }
}
