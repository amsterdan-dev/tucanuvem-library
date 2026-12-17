using Shipping;
using Xunit;

public class PostageTests
{
    [Theory]
    [InlineData(1, 1200)]
    [InlineData(499, 1200)]
    [InlineData(500, 1200)]
    [InlineData(501, 1440)]
    [InlineData(749, 1440)]
    [InlineData(750, 1440)]
    [InlineData(751, 1680)]
    [InlineData(1001, 1920)]
    [InlineData(30_000, 29_520)]
    public void CobraPorFracaoIniciada(int grams, int cents)
    {
        Assert.Equal(cents, Postage.Cents(grams));
    }

    [Theory]
    [InlineData(int.MinValue)]
    [InlineData(-1)]
    [InlineData(0)]
    [InlineData(30_001)]
    [InlineData(int.MaxValue)]
    public void RejeitaPesoForaDaTabela(int grams)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Postage.Cents(grams));
    }
}
