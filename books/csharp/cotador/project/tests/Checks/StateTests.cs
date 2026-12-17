using Freight;
using Xunit;

public class StateTests
{
    [Theory]
    [InlineData(true, Status.Accepted)]
    [InlineData(false, Status.Declined)]
    public void MantemPrimeiraDecisao(bool accept, Status expected)
    {
        var quote = new Quote(new Offer("norte", 1321));
        Assert.Equal(Status.Pending, quote.Status);
        Func<bool> decide = accept ? quote.Accept : quote.Decline;
        Func<bool> reverse = accept ? quote.Decline : quote.Accept;
        Assert.True(decide());
        Assert.False(decide());
        Assert.Throws<DecisionConflict>(() => reverse());
        Assert.Equal(expected, quote.Status);
        Assert.Equal(1321, quote.Cents);
    }
}
