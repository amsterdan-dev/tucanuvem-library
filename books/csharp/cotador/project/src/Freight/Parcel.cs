namespace Freight;

public enum Zone { City, Hills }

public sealed record Parcel
{
    public int Grams { get; }
    public Zone Zone { get; }

    public Parcel(int grams, Zone zone)
    {
        Tariff.Validate(grams);
        if (!Enum.IsDefined(zone)) throw new ArgumentOutOfRangeException(nameof(zone));
        Grams = grams;
        Zone = zone;
    }
}

public static class Rules
{
    public static int Public(Parcel item) => Tariff.Price(item.Grams) + (item.Zone switch
    {
        Zone.City => 0,
        Zone.Hills => 400,
        _ => throw new ArgumentOutOfRangeException(nameof(item))
    });

    public static int Calculate(Parcel item, Func<Parcel, int> rule) => rule(item);
}
