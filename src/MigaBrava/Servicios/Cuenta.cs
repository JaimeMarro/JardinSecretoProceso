using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MigaBrava.Datos;

namespace MigaBrava.Servicios;

public static class Cuenta
{
    public static async Task Configurar(TiendaDb db, IPasswordHasher<Administrador> hasher)
    {
        Console.WriteLine("Nueva contraseña para admin (12 a 128 caracteres)");
        string clave = "";
        if (Console.IsInputRedirected) clave = Console.ReadLine() ?? "";
        else
        {
            while (true)
            {
                var tecla = Console.ReadKey(true);
                if (tecla.Key == ConsoleKey.Enter) break;
                if (tecla.Key == ConsoleKey.Backspace && clave.Length > 0) clave = clave[..^1];
                else if (!char.IsControl(tecla.KeyChar)) clave += tecla.KeyChar;
            }
        }
        if (clave.Trim().Length < 12 || clave.Length > 128)
            throw new ArgumentException("Usa entre 12 y 128 caracteres.");
        var admin = await db.Administradores.SingleOrDefaultAsync(a => a.Usuario == "admin");
        if (admin is null)
        {
            admin = new Administrador { Usuario = "admin" };
            db.Add(admin);
        }
        admin.Hash = hasher.HashPassword(admin, clave);
        admin.Sello = Guid.NewGuid();
        await db.SaveChangesAsync();
        Console.WriteLine("Acceso admin actualizado. Las sesiones anteriores se invalidaron.");
    }
}
