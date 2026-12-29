using Microsoft.Extensions.Configuration;
using MigaBrava.Datos;
using MigaBrava.Servicios;

namespace MigaBrava.Tests;

public class PedidosTests
{
    private sealed class Reloj(DateTimeOffset fecha) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => fecha.ToUniversalTime();
    }

    private static Horario Local(int hora, int minuto, int apertura = 11, int cierre = 22)
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Tienda:Apertura"] = apertura.ToString(), ["Tienda:Cierre"] = cierre.ToString()
        }).Build();
        return new Horario(new Reloj(new DateTimeOffset(2026, 12, 31, hora, minuto, 0, TimeSpan.FromHours(-6))), config);
    }

    [Theory]
    [InlineData(10, 59, false)]
    [InlineData(11, 0, true)]
    [InlineData(21, 59, true)]
    [InlineData(22, 0, false)]
    public void RespetaElHorarioLocal(int h, int m, bool abierto) =>
        Assert.Equal(abierto, Local(h, m).Abierto);

    [Fact]
    public void EvitaHorasPasadasYExigeVeinteMinutosDeAnticipacion()
    {
        var horario = Local(11, 11);
        var turnos = horario.Turnos();
        Assert.Equal(12, turnos.First().Value.Hour);
        Assert.All(turnos, turno =>
        {
            Assert.True(turno.Value >= horario.Ahora.AddMinutes(20));
            Assert.InRange(turno.Value.Hour, 11, 21);
            Assert.Equal(turno.Key, turno.Value.ToUnixTimeSeconds());
        });
        Assert.Equal(new DateTime(2027, 1, 2), turnos.Last().Value.Date);
    }

    [Fact]
    public void AlCerrarSoloOfreceLosDosDiasSiguientes()
    {
        var turnos = Local(22, 0).Turnos();
        Assert.Equal(44, turnos.Count);
        Assert.Equal(1, turnos.First().Value.Day);
    }

    [Fact]
    public void EntiendeTurnosQueCruzanMedianoche()
    {
        Assert.True(Local(0, 15, 16, 2).Abierto);
        Assert.False(Local(2, 0, 16, 2).Abierto);
        Assert.True(Local(23, 30, 16, 2).Abierto);
    }

    [Fact]
    public void UnPedidoFinalizadoNoPuedeReabrirse()
    {
        var pedido = new Pedido();
        Assert.Contains(Estado.Preparando, pedido.Siguientes);
        Assert.DoesNotContain(Estado.Entregado, pedido.Siguientes);
        pedido.Estado = Estado.Preparando;
        Assert.Contains(Estado.Listo, pedido.Siguientes);
        pedido.Estado = Estado.Listo;
        Assert.Contains(Estado.Entregado, pedido.Siguientes);
        pedido.Estado = Estado.Entregado;
        Assert.Empty(pedido.Siguientes);
        pedido.Estado = Estado.Cancelado;
        Assert.Empty(pedido.Siguientes);
    }
}
