using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace MigaBrava.Datos;

[Index(nameof(Nombre), IsUnique = true)]
public class Categoria
{
    public int Id { get; set; }
    [MaxLength(50)] public string Nombre { get; set; } = "";
    [MaxLength(200)] public string? Descripcion { get; set; }
    public List<Producto> Productos { get; set; } = [];
}

public class Producto
{
    public int Id { get; set; }
    public int CategoriaId { get; set; }
    public Categoria Categoria { get; set; } = null!;
    [MaxLength(80)] public string Nombre { get; set; } = "";
    [MaxLength(300)] public string Descripcion { get; set; } = "";
    [Precision(10, 2)] public decimal Precio { get; set; }
    public bool Disponible { get; set; } = true;
    [MaxLength(80)] public string Imagen { get; set; } = "/marca.svg";
    public Foto? Foto { get; set; }
    public List<Opcion> Opciones { get; set; } = [];
    [Timestamp] public byte[] Version { get; set; } = [];
}

public class Foto
{
    [Key, ForeignKey(nameof(Producto))] public int ProductoId { get; set; }
    public Producto Producto { get; set; } = null!;
    public byte[] Datos { get; set; } = [];
}

public enum TipoOpcion { Sabor, Extra }

[Index(nameof(ProductoId), nameof(Tipo), nameof(Nombre), IsUnique = true)]
public class Opcion
{
    public int Id { get; set; }
    public int ProductoId { get; set; }
    public TipoOpcion Tipo { get; set; }
    [MaxLength(60)] public string Nombre { get; set; } = "";
    [Precision(10, 2)] public decimal Precio { get; set; }
}
