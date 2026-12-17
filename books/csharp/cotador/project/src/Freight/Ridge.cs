namespace Freight;

public sealed class Ridge(Func<int, int?> request) : IRate
{
    private const decimal GramsPerOunce = 28.349523125m;

    public int? Quote(Parcel item)
    {
        if (item.Zone != Zone.Hills) return null;
        var ounces = (int)decimal.Ceiling(item.Grams / GramsPerOunce);
        var cents = request(ounces);
        if (cents < 0) throw new InvalidDataException("Valor inválido da Serra.");
        return cents;
    }
}
