using Freight;
using Xunit;

public class RuleTests
{
    [Theory]
    [InlineData(Zone.City, 1400)]
    [InlineData(Zone.Hills, 1800)]
    public void CobraPorRegiao(Zone zone, int expected)
    {
        var box = new Parcel(1001, zone);
        Assert.Equal(expected, Rules.Calculate(box, Rules.Public));
        Assert.Equal(1400, Rules.Calculate(box, p => Tariff.Price(p.Grams)));
    }

    [Fact]
    public void NaoAceitaRegiaoInventada() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => new Parcel(1, (Zone)99));
}
