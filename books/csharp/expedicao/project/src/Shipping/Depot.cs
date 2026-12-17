namespace Shipping;

public sealed class KeyConflict : Exception;

public sealed class Depot : ICarrier
{
    private readonly Dictionary<Guid, Label> labels = [];
    private readonly Lock gate = new();

    public int Count { get { lock (gate) return labels.Count; } }

    public Label Issue(Guid key, Parcel parcel)
    {
        lock (gate)
        {
            if (labels.TryGetValue(key, out var saved))
            {
                if (saved.Shipment != parcel.Shipment || saved.Grams != parcel.Grams)
                    throw new KeyConflict();
                return saved;
            }
            var label = new Label(parcel.Shipment, parcel.Grams, labels.Count + 1);
            labels.Add(key, label);
            return label;
        }
    }
}
