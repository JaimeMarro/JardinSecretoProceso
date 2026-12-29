using MigaBrava.Datos;
using MigaBrava.Servicios;

namespace MigaBrava.Tests;

public class CarritoTests
{
    private readonly Producto plato = new()
    {
        Id = 42, Nombre = "Hamburguesa", Precio = 6.25m,
        Opciones =
        [
            new() { Id = 1, Nombre = "Clásica", Tipo = TipoOpcion.Sabor },
            new() { Id = 2, Nombre = "Ahumada", Tipo = TipoOpcion.Sabor, Precio = 0.50m },
            new() { Id = 3, Nombre = "Queso", Tipo = TipoOpcion.Extra, Precio = 0.35m },
            new() { Id = 4, Nombre = "Tocino", Tipo = TipoOpcion.Extra, Precio = 1m }
        ]
    };

    [Fact]
    public void CobraTodosLosExtrasYSaboresPorCadaUnidad()
    {
        var linea = Carrito.Cotizar(plato, new(42, 2, [4, 3], 3), Guid.NewGuid());
        Assert.NotNull(linea);
        Assert.Equal(8.10m, linea.Unitario);
        Assert.Equal(24.30m, linea.Subtotal);
        Assert.Equal("Ahumada, Queso, Tocino", linea.Opciones);
        var detalle = linea.Detalle();
        plato.Precio = 100;
        plato.Nombre = "Otra";
        plato.Opciones.Clear();
        Assert.Equal(24.30m, detalle.Subtotal);
        Assert.Equal("Hamburguesa", detalle.Producto);
        Assert.Equal("Ahumada, Queso, Tocino", detalle.Opciones);
    }

    [Fact]
    public void CuentaUnidadesEnLugarDeFilas()
    {
        var cesta = new Cesta
        {
            Lineas =
            [
                Carrito.Cotizar(plato, new(42, 1, [3], 2), Guid.NewGuid())!,
                Carrito.Cotizar(plato, new(42, 2, [], 1), Guid.NewGuid())!
            ]
        };
        Assert.Equal(3, cesta.Cantidad);
        Assert.Equal(19.95m, cesta.Total);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    [InlineData(21)]
    public void RechazaCantidadesFueraDelRango(int cantidad) =>
        Assert.Null(Carrito.Cotizar(plato, new(42, 1, [], cantidad), Guid.NewGuid()));

    [Theory]
    [InlineData(null)]
    [InlineData(3)]
    [InlineData(99)]
    public void ExigeUnSaborDelProducto(int? sabor) =>
        Assert.Null(Carrito.Cotizar(plato, new(42, sabor, [], 1), Guid.NewGuid()));

    [Fact]
    public void RechazaExtrasRepetidosAjenosOSabores()
    {
        foreach (int[] ids in new int[][] { [3, 3], [1], [81] })
            Assert.Null(Carrito.Cotizar(plato, new(42, 1, ids, 1), Guid.NewGuid()));
    }

    [Fact]
    public void AceptaProductosSinOpcionesYRechazaLosAgotados()
    {
        plato.Opciones.Clear();
        var seleccion = new Seleccion(42, null, [], 1);
        Assert.NotNull(Carrito.Cotizar(plato, seleccion, Guid.NewGuid()));
        plato.Disponible = false;
        Assert.Null(Carrito.Cotizar(plato, seleccion, Guid.NewGuid()));
        Assert.Null(Carrito.Cotizar(null, seleccion, Guid.NewGuid()));
    }
}
