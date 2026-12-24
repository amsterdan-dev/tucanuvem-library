using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Shop.Api.Catalog;
using Shop.Application.Ordering;
using Shop.Domain.Ordering;

namespace Shop.Api.Persistence;

internal sealed class OrderStore(ShopDb db, CatalogStock stock) : IOrderStore
{
    public async IAsyncEnumerable<OrderKey> FindExpired(DateTimeOffset cutoff,
        [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken ct)
    {
        const int pageSize = 100;
        var candidates = db.Orders.AsNoTracking()
            .Where(order => order.Status == OrderStatus.AwaitingPayment && order.PlacedAt <= cutoff);
        var expired = candidates;
        while (true)
        {
            // Materialize one page and close the reader before releasing stock.
            var page = await expired.OrderBy(order => order.PlacedAt).ThenBy(order => order.Id)
                .Select(order => new { order.BuyerId, order.Id, order.PlacedAt }).Take(pageSize).ToListAsync(ct);
            foreach (var row in page)
                yield return new OrderKey(row.BuyerId, row.Id);
            if (page.Count < pageSize) yield break;

            // Successfully cancelled orders leave the result set. An offset would skip rows.
            var last = page[^1];
            expired = candidates.Where(order => order.PlacedAt > last.PlacedAt ||
                (order.PlacedAt == last.PlacedAt && order.Id.CompareTo(last.Id) > 0));
        }
    }

    public async Task<IOrderTransaction> Begin(OrderKey key, CancellationToken ct)
    {
        var transaction = await db.Database.BeginTransactionAsync(ct);
        try
        {
            await TransactionLock.Acquire(db, $"order:{key.OrderId:N}", ct);
            var order = await db.Orders.SingleOrDefaultAsync(
                row => row.BuyerId == key.BuyerId && row.Id == key.OrderId, ct);
            return new OrderTransaction(db, stock, transaction, order);
        }
        catch
        {
            await transaction.DisposeAsync();
            throw;
        }
    }

    private sealed class OrderTransaction(ShopDb db, CatalogStock stock, IDbContextTransaction transaction, Order? order)
        : IOrderTransaction
    {
        public Order? Order { get; } = order;

        public Task Release(int productId, int quantity, CancellationToken ct) =>
            stock.Release(productId, quantity, ct);

        public async Task QueueReceipt(DateTimeOffset availableAt, CancellationToken ct)
        {
            var paid = Order ?? throw new InvalidOperationException("The order is missing.");
            var email = await db.Users.Where(user => user.Id == paid.BuyerId).Select(user => user.Email).SingleAsync(ct)
                ?? throw new InvalidOperationException("The buyer has no email address.");
            db.OrderNotices.Add(new() { OrderId = paid.Id, Recipient = email, AvailableAt = availableAt });
        }

        public async Task Commit(CancellationToken ct)
        {
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
        }

        public ValueTask DisposeAsync() => transaction.DisposeAsync();
    }
}
