using Freight;
using Xunit;

public class RouteTests
{
    [Theory]
    [InlineData(1001, "norte", 1321)]
    [InlineData(10000, "norte", 9420)]
    [InlineData(10001, "sul", 5850)]
    public void PriorizaPrimeiraAceitacao(int grams, string carrier, int cents)
    {
        var result = Route.Standard().Find(new Parcel(grams, Zone.City));
        Assert.Equal(new Offer(carrier, cents), result);
    }

    [Fact]
    public void TodosPodemRecusar() =>
        Assert.Null(Route.Standard().Find(new Parcel(10001, Zone.Hills)));

    [Fact]
    public void ZeroInterrompeABusca()
    {
        var bomb = new South((_, _) => throw new InvalidOperationException());
        var route = new Route("brinde", new South((_, _) => 0), new Route("outro", bomb));
        Assert.Equal(new Offer("brinde", 0), route.Find(new Parcel(1, Zone.City)));
    }

    [Fact]
    public void FalhaTecnicaNaoAutorizaTroca()
    {
        var defect = new South((_, _) => -2);
        var route = new Route("defeito", defect, Route.Standard());
        Assert.Throws<InvalidDataException>(() => route.Find(new Parcel(1, Zone.City)));
    }
}
