using Tarifa;
using Xunit;

public class VoucherTests
{
    [Theory]
    [InlineData(1599, 1399)]
    [InlineData(3200, 2800)]
    [InlineData(1600, 1200)]
    [InlineData(850, 650)]
    [InlineData(1200, 1000)]
    [InlineData(150, 0)]
    [InlineData(0, 0)]
    public void AplicaUmaCortesia(int gross, int net)
    {
        var total = new Amount(gross);
        Assert.Equal(net, total.WithVoucher().Cents);
        Assert.Equal(gross, total.Cents);
    }
}
