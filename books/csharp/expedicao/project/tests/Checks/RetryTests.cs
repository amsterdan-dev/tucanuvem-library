using Shipping;
using Xunit;

public class RetryTests
{
    private sealed class LostReply(Depot depot) : ICarrier
    {
        public int Attempts { get; private set; }

        public Label Issue(Guid key, Parcel parcel)
        {
            Attempts++;
            var confirmed = depot.Issue(key, parcel);
            if (Attempts == 1) throw new TimeoutException();
            return confirmed;
        }
    }

    [Fact]
    public void UmaRespostaPerdidaNaoDuplicaAEtiqueta()
    {
        var depot = new Depot();
        var carrier = new LostReply(depot);
        var desk = new Desk(carrier);
        var parcel = new Parcel(Guid.NewGuid(), 500);

        var label = desk.Send(parcel);

        Assert.Equal(2, carrier.Attempts);
        Assert.Equal(parcel.Shipment, label.Shipment);
        Assert.Equal(1, depot.Count);
    }

    [Fact]
    public void RepetirAMesmaRemessaDevolveOComprovanteOriginal()
    {
        var depot = new Depot();
        var parcel = new Parcel(Guid.NewGuid(), 500);

        var first = new Desk(depot).Send(parcel);
        var again = new Desk(depot).Send(parcel);

        Assert.Equal(first, again);
        Assert.Equal(1, depot.Count);
    }

    [Fact]
    public void PesoDiferenteComAMesmaChaveNaoSubstituiOOriginal()
    {
        var depot = new Depot();
        var desk = new Desk(depot);
        var parcel = new Parcel(Guid.NewGuid(), 500);
        var first = desk.Send(parcel);

        Assert.Throws<KeyConflict>(() => desk.Send(parcel with { Grams = 501 }));

        Assert.Equal(first, desk.Send(parcel));
        Assert.Equal(1, depot.Count);
    }
}
