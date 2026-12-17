namespace Freight;

public static class Tariff
{
    internal static void Validate(int grams)
    {
        if (grams is < 1 or > 30_000)
            throw new ArgumentOutOfRangeException(nameof(grams));
    }

    public static int Price(int grams)
    {
        Validate(grams);
        var kilos = 1 + (grams - 1) / 1000;
        return 900 + 250 * kilos;
    }
}
