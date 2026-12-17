using Microsoft.Extensions.Time.Testing;
using Tarifa;
using Xunit;

public class DeskTests
{
    [Fact]
    public void ReciboMudaDepoisDaVirada()
    {
        var midnight = new DateTimeOffset(2026, 12, 18, 3, 0, 0, TimeSpan.Zero);
        var clock = new FakeTimeProvider(midnight);
        var desk = new Desk(clock);
        var entry = midnight.AddMinutes(-15);
        Assert.Equal(600, desk.Now(entry).Cents);

        clock.Advance(TimeSpan.FromSeconds(1));
        Assert.Equal(1200, desk.Now(entry).Cents);
    }
}
