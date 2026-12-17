using Tarifa;
using Xunit;

public class PrinterTests
{
    [Theory]
    [InlineData(0, "L|ISENTO ")]
    [InlineData(1, "P|000,01")]
    [InlineData(850, "P|008,50")]
    [InlineData(1200, "P|012,00")]
    [InlineData(49600, "P|496,00")]
    public void PreservaLinha(int cents, string observed) =>
        Assert.Equal(observed, LegacyPrinter.Line(cents));
}
