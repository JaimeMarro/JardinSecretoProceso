using Microsoft.EntityFrameworkCore;
namespace MigaBrava.Datos;

public static class Demo
{
    public static async Task Inicializar(TiendaDb db)
    {
        await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        if (!await db.Instalaciones.AnyAsync())
        {
            db.Instalaciones.Add(new Instalacion());
            if (!await db.Categorias.AnyAsync()) await Cargar(db);
            await db.SaveChangesAsync();
        }
        await tx.CommitAsync();
    }

    private static async Task Cargar(TiendaDb db)
    {
        var hamburguesas = new Categoria { Nombre = "Hamburguesas" };
        var lados = new Categoria { Nombre = "Acompañamientos" };
        var bebidas = new Categoria { Nombre = "Bebidas" };
        var postres = new Categoria { Nombre = "Postres" };
        db.Categorias.AddRange(hamburguesas, lados, bebidas, postres);
        await db.SaveChangesAsync();

        db.Productos.AddRange(
            Crear(hamburguesas, "La Doble Brava", "Doble carne smash, cheddar, cebolla caramelizada, pepinillos y salsa Brava.", 7.50m, "doble",
                Extra("Tocino", 1), Extra("Cheddar", .50m), Extra("Carne extra", 2)),
            Crear(hamburguesas, "Pollo Crujiente", "Pollo empanizado, ensalada de repollo fresco y mayonesa de limón.", 6.25m, "pollo",
                Sabor("Clásico"), Sabor("Picante"), Extra("Pepinillos", .35m)),
            Crear(hamburguesas, "La Ahumada", "Carne a la plancha, tocino, aros de cebolla, cheddar y salsa BBQ.", 7.95m, "bbq",
                Extra("Doble carne", 2), Extra("Cheddar", .50m)),
            Crear(lados, "Papas al romero", "Papas doradas con sal de mar, romero fresco y un toque de alioli.", 2.50m, "papas",
                Sabor("Alioli"), Sabor("Chipotle"), Extra("Salsa adicional", .50m)),
            Crear(lados, "Aros de cebolla", "Cebolla dulce con cubierta crujiente y salsa de tomate.", 3.25m, "aros"),
            Crear(lados, "Papas Bravas", "Papas fritas con cheddar fundido, tocino crujiente y cebollín.", 4.50m, "bravas",
                Extra("Jalapeños", .50m)),
            Crear(bebidas, "Limonada de la casa", "Limón recién exprimido, hierbabuena y mucho hielo.", 2.25m, "limonada",
                Sabor("Natural"), Sabor("Con soda", .50m)),
            Crear(bebidas, "Jamaica cítrica", "Infusión fría de flor de Jamaica con naranja fresca.", 1.95m, "jamaica"),
            Crear(postres, "Brownie con helado", "Chocolate intenso, helado de vainilla y salsa de cacao.", 3.95m, "brownie",
                Extra("Otra bola de helado", 1)));
        await db.SaveChangesAsync();
    }

    private static Producto Crear(Categoria categoria, string nombre, string descripcion, decimal precio,
        string foto, params Opcion[] opciones) => new()
        {
            Categoria = categoria, Nombre = nombre, Descripcion = descripcion, Precio = precio,
            Imagen = $"/fotos/{foto}.webp", Opciones = [.. opciones]
        };

    private static Opcion Extra(string nombre, decimal precio) =>
        new() { Nombre = nombre, Precio = precio, Tipo = TipoOpcion.Extra };
    private static Opcion Sabor(string nombre, decimal precio = 0) =>
        new() { Nombre = nombre, Precio = precio, Tipo = TipoOpcion.Sabor };
}
