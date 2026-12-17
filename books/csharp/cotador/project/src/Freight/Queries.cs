using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;

namespace Freight;

public sealed record PendingWithin(int MaxCents)
{
    public Expression<Func<Quote, bool>> Criteria =>
        q => q.Status == Status.Pending && q.Cents <= MaxCents;
}

public interface IQuotes
{
    void Add(Quote quote);
    Offer[] Shortlist(PendingWithin filter);
}

public sealed class Quotes(Ledger db) : IQuotes
{
    public void Add(Quote quote) => db.Quotes.Add(quote);

    public Offer[] Shortlist(PendingWithin filter) =>
        db.Quotes.AsNoTracking().Where(filter.Criteria)
            .OrderBy(q => q.Cents).ThenBy(q => q.Id).Take(2)
            .Select(q => new Offer(q.Carrier, q.Cents)).ToArray();
}
