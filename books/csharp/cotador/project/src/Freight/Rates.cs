namespace Freight;

public interface IRate
{
    int? Quote(Parcel item);
}

public sealed class Retail : IRate
{
    public int? Quote(Parcel item) => Rules.Public(item);
}

public sealed class Contract : IRate
{
    private readonly int limit;
    private readonly int hillsFee;

    public Contract(int limit, int hillsFee)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(limit, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(limit, Tariff.MaxGrams);
        ArgumentOutOfRangeException.ThrowIfNegative(hillsFee);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(hillsFee, int.MaxValue - Tariff.Price(limit));
        this.limit = limit;
        this.hillsFee = hillsFee;
    }

    public int? Quote(Parcel item)
    {
        if (item.Grams > limit) return null;
        return checked(Tariff.Price(item.Grams) + (item.Zone == Zone.Hills ? hillsFee : 0));
    }
}

public static class Rates
{
    public static IRate For(string code) => code switch
    {
        "norte" => new North((kg, area) => kg > 10 ? null :
            3m + kg * 10m + (area == "S" ? 4m : 0m)),
        "sul" => new South((packs, remote) =>
            remote ? -1 : 800 + 50 * packs),
        "serra" => new Ridge(oz => oz > 700 ? null : 1800 + 3 * oz),
        "loja" => new Retail(),
        "clube" => new Contract(5000, 100),
        _ => throw new ArgumentException("Contrato desconhecido.", nameof(code))
    };
}
