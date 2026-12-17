namespace Shipping;

public record Parcel(Guid Shipment, int Grams);
public record Label(Guid Shipment, int Grams, int Number);

public interface ICarrier
{
    Label Issue(Guid key, Parcel parcel);
}

public sealed class Desk(ICarrier carrier)
{
    public Label Send(Parcel parcel)
    {
        Label Attempt() => carrier.Issue(parcel.Shipment, parcel);
        try
        {
            return Attempt();
        }
        catch (TimeoutException)
        {
            return Attempt();
        }
    }
}
