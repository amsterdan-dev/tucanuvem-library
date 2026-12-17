using FsCheck;
using FsCheck.Fluent;
using FsCheck.Xunit;
using Shipping;
using Xunit;

public record Weight(int Grams);

public static class Samples
{
    public static Arbitrary<Weight> Valid() =>
        Arb.From(Gen.Choose(1, 30_000).Select(n => new Weight(n)), Smaller);

    private static IEnumerable<Weight> Smaller(Weight weight)
    {
        for (int step = weight.Grams / 2; step > 0; step /= 2)
            yield return new Weight(weight.Grams - step);
    }
}

public class PostageProperties
{
    [Property(Arbitrary = new[] { typeof(Samples) }, MaxTest = 300)]
    public void CompraACapacidadeMinima(Weight weight)
    {
        int extra = Postage.Cents(weight.Grams) - 1200;
        Assert.True(extra >= 0);
        Assert.Equal(0, extra % 240);

        int capacity = 500 + 250 * (extra / 240);
        Assert.True(weight.Grams <= capacity);
        Assert.True(extra == 0 || weight.Grams > capacity - 250);
    }

    [Property(MaxTest = 100)]
    public void NaoVendeForaDaTabela(int sample)
    {
        int distance = (int)(Math.Abs((long)sample) % 1_000_000);
        Assert.Throws<ArgumentOutOfRangeException>(() => Postage.Cents(-distance));
        Assert.Throws<ArgumentOutOfRangeException>(() => Postage.Cents(30_001 + distance));
    }
}
