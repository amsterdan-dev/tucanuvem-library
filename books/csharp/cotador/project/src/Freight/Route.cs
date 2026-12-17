namespace Freight;

public sealed record Offer(string Carrier, int Cents);

public sealed class Route(string code, IRate price, Route? next = null)
{
    public Offer? Find(Parcel item) => price.Quote(item) is int cents
        ? new Offer(code, cents)
        : next?.Find(item);

    public static Route Standard() => Build(null);

    public static Route Extended() => Build(new Route("serra", Rates.For("serra")));

    private static Route Build(Route? last)
    {
        var south = new Route("sul", Rates.For("sul"), last);
        return new Route("norte", new Wrapped(new Promotion(Rates.For("norte"))), south);
    }
}
