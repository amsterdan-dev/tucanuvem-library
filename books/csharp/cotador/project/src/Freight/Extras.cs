namespace Freight;

public sealed class Wrapped(IRate inner) : IRate
{
    public int? Quote(Parcel item) => checked(inner.Quote(item) + 150);
}

public sealed class Promotion(IRate inner) : IRate
{
    public int? Quote(Parcel item)
    {
        if (inner.Quote(item) is not int cents) return null;
        return (int)decimal.Round(cents * 0.90m, 0, MidpointRounding.AwayFromZero);
    }
}
