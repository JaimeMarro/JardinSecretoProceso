using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using MigaBrava.Datos;

namespace MigaBrava.Controllers;

[ResponseCache(NoStore = true)]
public class AccesoController(TiendaDb db, IPasswordHasher<Administrador> hasher) : Controller
{
    [HttpGet("/acceso")]
    [HttpGet("/Auth/Login")]
    public IActionResult Index() => User.Identity?.IsAuthenticated == true ? Redirect("/admin") : View();

    [HttpPost("/acceso"), EnableRateLimiting("acceso")]
    public async Task<IActionResult> Entrar(string? usuario, string? clave, string? returnUrl)
    {
        var cuenta = await db.Administradores.AsNoTracking().SingleOrDefaultAsync(a => a.Usuario == "admin");
        if (cuenta == null || clave is not { Length: > 0 and <= 128 }
            || hasher.VerifyHashedPassword(cuenta, cuenta.Hash, clave) == PasswordVerificationResult.Failed
            || !string.Equals(cuenta.Usuario, usuario?.Trim(), StringComparison.OrdinalIgnoreCase))
        {
            ModelState.AddModelError("", "Usuario o contraseña incorrectos.");
            return View("Index");
        }
        var identidad = new ClaimsIdentity(new[]
        {
            new Claim(ClaimTypes.Name, cuenta.Usuario), new Claim(ClaimTypes.Role, "Admin"),
            new Claim("sello", cuenta.Sello.ToString())
        }, CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(new ClaimsPrincipal(identidad));
        return LocalRedirect(Url.IsLocalUrl(returnUrl) ? returnUrl : "/admin");
    }

    [Authorize, HttpPost("/salir")]
    public async Task<IActionResult> Salir()
    {
        await HttpContext.SignOutAsync();
        return Redirect("/");
    }
}
