using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace MigaBrava.Datos;

public enum Entrega { Recoger, Restaurante, Domicilio }
public enum Estado { Pendiente, Preparando, Listo, Entregado, Cancelado }

[Index(nameof(Clave), IsUnique = true)]
[Index(nameof(Estado), nameof(Programado))]
public class Pedido
{
    public int Id { get; set; }
    public Guid Clave { get; set; }
    public DateTimeOffset Creado { get; set; }
    public DateTimeOffset Programado { get; set; }
    public Entrega Entrega { get; set; }
    [MaxLength(80)] public string Nombre { get; set; } = "";
    [MaxLength(8)] public string Telefono { get; set; } = "";
    [MaxLength(250)] public string? Direccion { get; set; }
    [MaxLength(250)] public string? Nota { get; set; }
    [ConcurrencyCheck] public Estado Estado { get; set; }
    [Precision(14, 2)] public decimal Total { get; set; }
    public List<Detalle> Detalles { get; set; } = [];

    public Estado[] Siguientes => Estado switch
    {
        Estado.Pendiente => [Estado.Preparando, Estado.Cancelado],
        Estado.Preparando => [Estado.Listo, Estado.Cancelado],
        Estado.Listo => [Estado.Entregado, Estado.Cancelado],
        _ => []
    };

    public string Modalidad => Entrega switch
    {
        Entrega.Restaurante => "En el local",
        Entrega.Domicilio => "A domicilio",
        _ => "Para recoger"
    };
}

// Conserva la descripción y el importe pactados aunque cambie el catálogo.
public class Detalle
{
    public int Id { get; set; }
    public int PedidoId { get; set; }
    [MaxLength(80)] public string Producto { get; set; } = "";
    [MaxLength(2000)] public string Opciones { get; set; } = "";
    [Precision(12, 2)] public decimal Unitario { get; set; }
    public int Cantidad { get; set; }
    public decimal Subtotal => Unitario * Cantidad;
}
