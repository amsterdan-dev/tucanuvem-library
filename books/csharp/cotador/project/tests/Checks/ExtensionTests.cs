using Freight;
using Xunit;

public class ExtensionTests
{
    [Theory]
    [InlineData(28, 1)]
    [InlineData(29, 2)]
    [InlineData(453, 16)]
    [InlineData(454, 17)]
    [InlineData(567, 21)]
    [InlineData(10001, 353)]
    public void EnviaOncasIniciadas(int grams, int expected)
    {
        var ridge = new Ridge(ounces => { Assert.Equal(expected, ounces); return 2100; });
        Assert.Equal(2100, ridge.Quote(new Parcel(grams, Zone.Hills)));
    }

    [Theory]
    [InlineData(1001, Zone.City)]
    [InlineData(1001, Zone.Hills)]
    [InlineData(10001, Zone.City)]
    [InlineData(30000, Zone.Hills)]
    public void PreservaRotasExistentes(int grams, Zone zone)
    {
        var box = new Parcel(grams, zone);
        Assert.Equal(Route.Standard().Find(box), Route.Extended().Find(box));
    }

    [Fact]
    public void AtendeTrechoAntesRecusado()
    {
        var box = new Parcel(10001, Zone.Hills);
        Assert.Null(Route.Standard().Find(box));
        Assert.Equal(new Offer("serra", 2859), Route.Extended().Find(box));
        Assert.Null(Route.Extended().Find(new Parcel(30000, Zone.Hills)));
    }

    [Fact]
    public void PreservaDefeitoDoParceiro()
    {
        var ridge = new Ridge(_ => -1);
        Assert.Null(ridge.Quote(new Parcel(28, Zone.City)));
        Assert.Throws<InvalidDataException>(() => ridge.Quote(new Parcel(28, Zone.Hills)));
    }
}
