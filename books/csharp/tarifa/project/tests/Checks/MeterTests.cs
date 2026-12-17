using Tarifa;
using Xunit;

public class MeterTests
{
    [Theory]
    [InlineData(101, 1600)]
    [InlineData(120, 1600)]
    [InlineData(121, 1600)]
    [InlineData(1440, 1600)]
    public void LimitaValorDoDia(int minutes, int expected) =>
        Assert.Equal(expected, Meter.Price(TimeSpan.FromMinutes(minutes)));

    [Theory]
    [InlineData(-1)]
    [InlineData(long.MinValue)]
    public void RecusaDuracaoNegativa(long ticks)
    {
        var error = Assert.Throws<ArgumentOutOfRangeException>(
            () => Meter.Price(TimeSpan.FromTicks(ticks)));
        Assert.Equal("stay", error.ParamName);
    }

    [Fact]
    public void RepresentaCentavosSemArredondar()
    {
        var price = Meter.Quote(TimeSpan.FromMinutes(41));
        Assert.Equal(850, price.Cents);
        Assert.Equal(8.50m, price.InReais);
    }

    [Fact]
    public void SegundaFracaoExtra()
    {
        var edge = TimeSpan.FromMinutes(60);
        Assert.Equal(850, Meter.Price(edge));
        Assert.Equal(1100, Meter.Price(edge + TimeSpan.FromTicks(1)));
    }

    [Theory]
    [InlineData(80, 1100)]
    [InlineData(81, 1350)]
    [InlineData(100, 1350)]
    public void MaisDeUmaFracao(int minutes, int expected) =>
        Assert.Equal(expected, Meter.Price(TimeSpan.FromMinutes(minutes)));

    [Theory]
    [InlineData(0, 0)]
    [InlineData(9, 0)]
    [InlineData(11, 600)]
    [InlineData(40, 600)]
    [InlineData(41, 850)]
    public void CobraAFaixaIniciada(int minutes, int expected)
    {
        Assert.Equal(expected, Meter.Price(TimeSpan.FromMinutes(minutes)));
    }

    [Fact]
    public void PrimeiroInstantePago()
    {
        var stay = TimeSpan.FromMinutes(10) + TimeSpan.FromTicks(1);
        Assert.Equal(600, Meter.Price(stay));
    }

    [Fact]
    public void DezMinutosAindaSaoGratis()
    {
        var stay = TimeSpan.FromMinutes(10);
        var cents = Meter.Price(stay);
        Assert.Equal(0, cents);
    }
}
