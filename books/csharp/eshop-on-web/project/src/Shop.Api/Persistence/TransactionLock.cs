using Microsoft.EntityFrameworkCore;

namespace Shop.Api.Persistence;

internal static class TransactionLock
{
    // An advisory lock is available even before the row corresponding to the key exists.
    public static Task<int> Acquire(ShopDb db, string key, CancellationToken ct) =>
        db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock(hashtextextended({key}, 0))", ct);
}
