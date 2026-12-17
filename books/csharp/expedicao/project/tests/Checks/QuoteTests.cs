using Microsoft.Extensions.Time.Testing;
using Shipping;
using Xunit;

public class QuoteTests
{
    [Fact]
    public void DezMinutosSaoUmLimiteExclusivo()
    {
        var start = new DateTimeOffset(2026, 12, 17, 14, 20, 0, TimeSpan.Zero);
        var clock = new FakeTimeProvider(start);
        var quotes = new Quotes(clock);
        var quote = quotes.Create(501);

        Assert.Equal(1440, quote.Cents);
        Assert.Equal(start.AddMinutes(10), quote.ExpiresAt);
        clock.Advance(TimeSpan.FromMinutes(10) - TimeSpan.FromTicks(1));
        Assert.Equal(quote, quotes.Current(quote.Id));

        clock.Advance(TimeSpan.FromTicks(1));
        Assert.Null(quotes.Current(quote.Id));
    }

    [Fact]
    public void AValidadePertenceACadaCotacao()
    {
        var clock = new FakeTimeProvider();
        var quotes = new Quotes(clock);
        var first = quotes.Create(500);
        clock.Advance(TimeSpan.FromMinutes(1));
        var second = quotes.Create(500);

        clock.Advance(TimeSpan.FromMinutes(9));

        Assert.Null(quotes.Current(first.Id));
        Assert.Equal(second, quotes.Current(second.Id));
        Assert.Null(quotes.Current(Guid.Empty));
    }
}
