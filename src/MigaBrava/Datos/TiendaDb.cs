using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace MigaBrava.Datos;

[Index(nameof(Usuario), IsUnique = true)]
public class Administrador
{
    public int Id { get; set; }
    [MaxLength(50)] public string Usuario { get; set; } = "";
    [MaxLength(512)] public string Hash { get; set; } = "";
    public Guid Sello { get; set; } = Guid.NewGuid();
}

public class Instalacion { public int Id { get; set; } }

public class TiendaDb(DbContextOptions<TiendaDb> options) : DbContext(options)
{
    public DbSet<Instalacion> Instalaciones => Set<Instalacion>();
    public DbSet<Administrador> Administradores => Set<Administrador>();
    public DbSet<Categoria> Categorias => Set<Categoria>();
    public DbSet<Producto> Productos => Set<Producto>();
    public DbSet<Opcion> Opciones => Set<Opcion>();
    public DbSet<Foto> Fotos => Set<Foto>();
    public DbSet<Pedido> Pedidos => Set<Pedido>();
    public DbSet<Detalle> Detalles => Set<Detalle>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<Categoria>().HasMany(c => c.Productos).WithOne(p => p.Categoria)
            .OnDelete(DeleteBehavior.Restrict);
        model.Entity<Producto>().ToTable(t => t.HasCheckConstraint("CK_Producto_Precio", "[Precio] > 0"));
        model.Entity<Opcion>().ToTable(t => t.HasCheckConstraint("CK_Opcion_Precio", "[Precio] >= 0"));
        model.Entity<Detalle>().ToTable(t => t.HasCheckConstraint("CK_Detalle_Valido",
            "[Cantidad] BETWEEN 1 AND 20 AND [Unitario] > 0"));
    }
}
