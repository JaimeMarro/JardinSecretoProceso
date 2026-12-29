using System.Globalization;

namespace MigaBrava.Servicios;

public class Horario(TimeProvider reloj, IConfiguration config)
{
    private static readonly TimeZoneInfo Zona = TimeZoneInfo.FindSystemTimeZoneById("America/El_Salvador");
    public int Apertura { get; } = config.GetValue("Tienda:Apertura", 11);
    public int Cierre { get; } = config.GetValue("Tienda:Cierre", 22);
    public DateTimeOffset Ahora => TimeZoneInfo.ConvertTime(reloj.GetUtcNow(), Zona);
    public bool Abierto => EnServicio(Ahora.Hour);
    public string Texto => $"{Apertura:00}:00 – {Cierre:00}:00";
    private bool EnServicio(int hora) => Apertura < Cierre
        ? hora >= Apertura && hora < Cierre
        : hora >= Apertura || hora < Cierre;

    public Dictionary<long, DateTimeOffset> Turnos()
    {
        var ahora = Ahora;
        var inicio = new DateTimeOffset(ahora.Date, ahora.Offset);
        var turnos = new Dictionary<long, DateTimeOffset>();
        for (var t = inicio; t < inicio.AddDays(3); t = t.AddMinutes(30))
        {
            if (t >= ahora.AddMinutes(20) && EnServicio(t.Hour))
                turnos.Add(t.ToUnixTimeSeconds(), t);
        }
        return turnos;
    }

    public static string Fecha(DateTimeOffset t) =>
        t.ToString("ddd d MMM · HH:mm", CultureInfo.GetCultureInfo("es-SV"));
}
