namespace Freight;

public sealed class North(Func<decimal, string, decimal?> request) : IRate
{
    public int? Quote(Parcel item)
    {
        var city = item.Zone == Zone.City ? "C" : "S";
        var reais = request(item.Grams / 1000m, city);
        if (reais is null) return null;
        var cents = reais.Value * 100m;
        if (cents < 0 || cents != decimal.Truncate(cents))
            throw new InvalidDataException("Valor inválido do Norte.");
        return checked((int)cents);
    }
}

public sealed class South(Func<int, bool, int> request) : IRate
{
    public int? Quote(Parcel item)
    {
        int packs = 1 + (item.Grams - 1) / 100;
        var result = request(packs, item.Zone == Zone.Hills);
        return result switch
        {
            -1 => null,
            < 0 => throw new InvalidDataException("Código desconhecido do Sul."),
            _ => result
        };
    }
}
