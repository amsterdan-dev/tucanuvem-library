using Tarifa;
using Xunit;

public class CalendarTests
{
    private static readonly DateTimeOffset Midnight =
        new(2026, 12, 18, 0, 0, 0, TimeSpan.FromHours(-3));

    [Theory]
    [InlineData(15, 0, 600)]
    [InlineData(15, 1, 1200)]
    [InlineData(5, 5, 0)]
    [InlineData(5, 6, 600)]
    [InlineData(150, 150, 3200)]
    [InlineData(15, 1441, 2800)]
    public void CortaNoHorarioDoPatio(int before, int after, int expected)
    {
        var start = Midnight.AddMinutes(-before).ToUniversalTime();
        var end = Midnight.AddMinutes(after);
        Assert.Equal(expected, Meter.Between(start, end).Cents);
    }
}
