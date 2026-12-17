namespace Freight;

public sealed class DecisionConflict(string message) : InvalidOperationException(message);

public enum Status { Pending, Accepted, Declined }

public sealed class Quote
{
    public Guid Id { get; private set; }
    public string Carrier { get; private set; }
    public int Cents { get; private set; }
    public Status Status { get; private set; }

    private Quote() { Carrier = null!; }

    public Quote(Offer offer)
    {
        Id = Guid.NewGuid();
        Carrier = offer.Carrier;
        Cents = offer.Cents;
        Status = Status.Pending;
    }

    public bool Accept() => Move(Current.Accept());
    public bool Decline() => Move(Current.Decline());

    private bool Move(Status target)
    {
        if (Status == target) return false;
        Status = target;
        return true;
    }

    private Phase Current => Status switch
    {
        Status.Pending => new Pending(),
        Status.Accepted => new Accepted(),
        Status.Declined => new Declined(),
        _ => throw new InvalidOperationException()
    };

    private abstract class Phase
    {
        public virtual Status Accept() => throw new DecisionConflict("Já recusada.");
        public virtual Status Decline() => throw new DecisionConflict("Já aceita.");
    }

    private sealed class Pending : Phase
    {
        public override Status Accept() => Status.Accepted;
        public override Status Decline() => Status.Declined;
    }

    private sealed class Accepted : Phase
    {
        public override Status Accept() => Status.Accepted;
    }

    private sealed class Declined : Phase
    {
        public override Status Decline() => Status.Declined;
    }
}
