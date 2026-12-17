using Shipping;
using Xunit;

public class CarrierTests
{
    private sealed class Unreachable : ICarrier
    {
        public int Calls { get; private set; }

        public Label Issue(Guid key, Parcel parcel)
        {
            Calls++;
            throw new TimeoutException();
        }
    }

    [Fact]
    public void DepoisDaSegundaTentativaOResultadoContinuaIncerto()
    {
        var carrier = new Unreachable();
        var desk = new Desk(carrier);

        Assert.Throws<TimeoutException>(() => desk.Send(new Parcel(Guid.NewGuid(), 1)));

        Assert.Equal(2, carrier.Calls);
    }
}
