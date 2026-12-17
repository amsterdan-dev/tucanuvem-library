using Freight;
using Xunit;

public class AdapterTests
{
    [Fact]
    public void NorteRecebeQuilosEDevolveReais()
    {
        var rate = new North((kg, area) =>
        {
            Assert.Equal(1.001m, kg);
            Assert.Equal("S", area);
            return 12.34m;
        });
        Assert.Equal(1234, rate.Quote(new Parcel(1001, Zone.Hills)));
    }

    [Theory]
    [InlineData(1000, 10)]
    [InlineData(1001, 11)]
    public void SulRecebePacotesIniciados(int grams, int packs)
    {
        var rate = new South((units, remote) =>
        {
            Assert.Equal(packs, units);
            Assert.False(remote);
            return 1234;
        });
        Assert.Equal(1234, rate.Quote(new Parcel(grams, Zone.City)));
    }

    [Fact]
    public void DistingueRecusaDeDefeito()
    {
        var box = new Parcel(1, Zone.City);
        Assert.Null(new South((_, _) => -1).Quote(box));
        Assert.Null(new North((_, _) => null).Quote(box));
        Assert.Throws<InvalidDataException>(() => new South((_, _) => -2).Quote(box));
        Assert.Throws<InvalidDataException>(() => new North((_, _) => 1.001m).Quote(box));
    }

    [Theory]
    [InlineData("norte", 1301)]
    [InlineData("sul", 1350)]
    public void ComparaNaMesmaUnidade(string code, int expected) =>
        Assert.Equal(expected, Rates.For(code).Quote(new Parcel(1001, Zone.City)));
}
