using Tarifa;
using Xunit;

public class WindowTests
{
    [Theory]
    [InlineData(-1)]
    [InlineData(44641)]
    public void RecusaJanelaForaDoContrato(int minutes)
    {
        var entry = DateTimeOffset.UnixEpoch;
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            Meter.Between(entry, entry.AddMinutes(minutes)));
    }

    [Fact]
    public void AdmiteTrintaEUmDiasAContarDaMeiaNoite()
    {
        var entry = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.FromHours(-3));
        Assert.Equal(49600, Meter.Between(entry, entry.AddDays(31)).Cents);
    }
}
