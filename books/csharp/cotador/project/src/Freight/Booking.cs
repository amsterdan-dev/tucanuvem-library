using Microsoft.EntityFrameworkCore;

namespace Freight;

public sealed class Dispatch
{
    public int Id { get; private set; }
    public Guid QuoteId { get; init; }
}

public sealed class Booking(Ledger db)
{
    public Status Decide(Guid id, bool accept)
    {
        var quote = db.Quotes.SingleOrDefault(q => q.Id == id)
            ?? throw new KeyNotFoundException();
        var changed = accept ? quote.Accept() : quote.Decline();
        if (!changed) return quote.Status;

        if (accept) db.Dispatches.Add(new Dispatch { QuoteId = id });
        db.SaveChanges();
        return quote.Status;
    }
}
