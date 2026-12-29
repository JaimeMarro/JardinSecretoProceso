using System.Globalization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MigaBrava.Datos;
using MigaBrava.Servicios;

var builder = WebApplication.CreateBuilder(args);
CultureInfo.DefaultThreadCurrentCulture = CultureInfo.GetCultureInfo("es-SV");
CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.GetCultureInfo("es-SV");
var services = builder.Services;
var conexion = builder.Configuration.GetConnectionString("MigaBrava")
    ?? throw new InvalidOperationException("Configura ConnectionStrings__MigaBrava para SQL Server.");
services.AddDbContext<TiendaDb>(o => o.UseSqlServer(conexion));
services.AddControllersWithViews(o =>
{
    o.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
    o.ModelBindingMessageProvider.SetValueMustBeANumberAccessor(_ => "Escribe un número válido.");
    o.ModelBindingMessageProvider.SetValueMustNotBeNullAccessor(_ => "Completa el campo.");
});
services.AddSingleton(TimeProvider.System);
services.AddSingleton<Horario>();
services.AddHttpContextAccessor();
services.AddScoped<Carrito>();
services.AddScoped<IPasswordHasher<Administrador>, PasswordHasher<Administrador>>();
services.AddDistributedMemoryCache();
services.AddSession(o =>
{
    o.IdleTimeout = TimeSpan.FromHours(3);
    o.Cookie.Name = "Miga.Cesta";
    o.Cookie.IsEssential = true;
    o.Cookie.HttpOnly = true;
    o.Cookie.SameSite = SameSiteMode.Lax;
});
services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(o =>
{
    o.Cookie.Name = "Miga.Equipo";
    o.Cookie.SameSite = SameSiteMode.Lax;
    o.LoginPath = "/acceso";
    o.ExpireTimeSpan = TimeSpan.FromHours(1);
    o.Events.OnValidatePrincipal = async context =>
    {
        var db = context.HttpContext.RequestServices.GetRequiredService<TiendaDb>();
        if (!Guid.TryParse(context.Principal?.FindFirst("sello")?.Value, out var sello)
            || !await db.Administradores.AnyAsync(a => a.Sello == sello))
            context.RejectPrincipal();
    };
});
services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = 429;
    o.OnRejected = (context, token) => new ValueTask(context.HttpContext.Response
        .WriteAsync("Demasiados intentos. Vuelve a intentarlo en un minuto.", token));
    foreach (var regla in new[] { ("acceso", 6), ("pedidos", 10) })
        o.AddPolicy(regla.Item1, http => RateLimitPartition.GetFixedWindowLimiter(
            http.Connection.RemoteIpAddress?.ToString() ?? "local",
            _ => new FixedWindowRateLimiterOptions { PermitLimit = regla.Item2, Window = TimeSpan.FromMinutes(1) }));
});

var app = builder.Build();
await using (var scope = app.Services.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<TiendaDb>();
    if (app.Environment.IsDevelopment() || args.Contains("--instalar"))
    {
        await db.Database.MigrateAsync();
        if (app.Configuration.GetValue<bool>("Tienda:Demo"))
            await Demo.Inicializar(db);
    }
    if (args.Contains("--admin"))
    {
        await Cuenta.Configurar(db, scope.ServiceProvider.GetRequiredService<IPasswordHasher<Administrador>>());
        return;
    }
    if (args.Contains("--instalar")) return;
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/error");
    app.UseHsts();
    app.UseHttpsRedirection();
}
app.Use(async (context, next) =>
{
    context.Response.Headers["X-Content-Type-Options"] = "nosniff";
    context.Response.Headers["Referrer-Policy"] = "no-referrer";
    context.Response.Headers["Content-Security-Policy"] =
        "default-src 'self'; object-src 'none'; base-uri 'self'; frame-ancestors 'none'; form-action 'self'";
    await next();
});
app.UseStaticFiles();
// Las vistas contienen datos de sesión y tokens de formulario específicos del visitante.
app.Use(async (context, next) =>
{
    context.Response.Headers.CacheControl = "no-cache, no-store";
    context.Response.Headers.Pragma = "no-cache";
    await next();
});
app.UseRouting();
app.UseRateLimiter();
app.UseSession();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.Run();
