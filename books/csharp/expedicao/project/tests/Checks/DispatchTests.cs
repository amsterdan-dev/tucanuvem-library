using Shipping;
using Xunit;

public class DispatchTests
{
    [Fact]
    public void RespostaNormalIdentificaARemessa()
    {
        var parcel = new Parcel(Guid.Parse("11111111-1111-4111-8111-111111111111"), 500);
        var desk = new Desk(new Depot());

        var label = desk.Send(parcel);

        Assert.Equal(parcel.Shipment, label.Shipment);
        Assert.Equal(500, label.Grams);
    }
}
