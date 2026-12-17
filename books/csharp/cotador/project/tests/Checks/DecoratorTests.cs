using Freight;
using Xunit;

public class DecoratorTests
{
    private static readonly Parcel Box = new(1001, Zone.City);

    [Fact]
    public void DescontoNaoAlcancaEmbalagem()
    {
        var north = Rates.For("norte");
        Assert.Equal(1321, new Wrapped(new Promotion(north)).Quote(Box));
        Assert.Equal(1306, new Promotion(new Wrapped(north)).Quote(Box));
        Assert.Equal(1301, north.Quote(Box));
    }

    [Fact]
    public void MeioCentavoSobeSemConsultarDuasVezes()
    {
        int calls = 0;
        var rate = new South((_, _) => { calls++; return 105; });
        Assert.Equal(95, new Promotion(rate).Quote(Box));
        Assert.Equal(1, calls);
    }

    [Fact]
    public void MantemRecusaMesmoComEmbalagem()
    {
        var rate = new Wrapped(new Promotion(Rates.For("sul")));
        Assert.Null(rate.Quote(new Parcel(1, Zone.Hills)));
    }
}
