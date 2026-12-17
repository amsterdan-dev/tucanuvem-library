namespace Shipping;

public static class Postage
{
    public static bool Accepts(int grams) => grams is >= 1 and <= 30_000;

    public static int Cents(int grams)
    {
        if (!Accepts(grams)) throw new ArgumentOutOfRangeException(nameof(grams));
        int extra = Math.Max(0, grams - 500);
        int blocks = (extra + 249) / 250;
        return 1200 + 240 * blocks;
    }
}
