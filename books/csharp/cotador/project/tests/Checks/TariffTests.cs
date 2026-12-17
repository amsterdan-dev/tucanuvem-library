using Freight;
using Xunit;

public class TariffTests
{
    [Theory]
    [InlineData(1, 1150)]
    [InlineData(1000, 1150)]
    [InlineData(1001, 1400)]
    [InlineData(30000, 8400)]
    public void CobraQuiloIniciado(int grams, int expected) =>
        Assert.Equal(expected, Tariff.Price(grams));

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(30001)]
    public void RecusaPesoInvalido(int grams) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => Tariff.Price(grams));
}
