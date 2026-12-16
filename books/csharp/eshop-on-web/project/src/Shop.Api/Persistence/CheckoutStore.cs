using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Shop.Api.Catalog;
using Shop.Api.Ordering;
using Shop.Api.Telemetry;
using Shop.Application.Checkout;
using Shop.Domain.Catalog;
using Shop.Domain.Ordering;

namespace Shop.Api.Persistence;

internal sealed class CheckoutStore(ShopDb db, CatalogStock stock) : ICheckoutStore
{
    public Task<Order?> FindAttempt(Guid buyerId, Guid requestId, CancellationToken ct) =>
        QueryAttempt(db, buyerId, requestId, ct);

    private static Task<Order?> QueryAttempt(ShopDb db, Guid buyerId, Guid requestId, CancellationToken ct) =>
        db.Orders.AsNoTracking().SingleOrDefaultAsync(x => x.BuyerId == buyerId && x.RequestId == requestId, ct);

    public async Task<ICheckoutTransaction> Begin(Guid buyerId, CancellationToken ct)
    {
        var owner = ShoppingSession.Account(buyerId);
        var transaction = await db.Database.BeginTransactionAsync(ct);
        try
        {
            await TransactionLock.Acquire(db, owner, ct);
            return new CheckoutTransaction(db, stock, transaction, buyerId, owner);
        }
        catch
        {
            await transaction.DisposeAsync();
            throw;
        }
    }

    private sealed class CheckoutTransaction(ShopDb db, CatalogStock stock, IDbContextTransaction transaction, Guid buyerId, string owner)
        : ICheckoutTransaction
    {
        public Task<Order?> FindAttempt(Guid requestId, CancellationToken ct) => QueryAttempt(db, buyerId, requestId, ct);

        public Task<Cart?> FindCart(CancellationToken ct) => db.Carts.SingleOrDefaultAsync(x => x.OwnerKey == owner, ct);

        public async Task<IReadOnlyList<Product>> LockProducts(int[] productIds, CancellationToken ct) =>
            await db.Products.FromSqlInterpolated($"""
                SELECT * FROM products WHERE "Id" = ANY ({productIds}) ORDER BY "Id" FOR UPDATE
                """).AsNoTracking().ToListAsync(ct);

        public async Task<bool> Reserve(int productId, int quantity, CancellationToken ct)
        {
            using var activity = ShopTelemetry.Activities.StartActivity("stock.reserve");
            return await stock.Reserve(productId, quantity, ct);
        }

        public async Task Commit(Order order, Cart cart, CancellationToken ct)
        {
            db.Orders.Add(order);
            db.Carts.Remove(cart);
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
        }

        public ValueTask DisposeAsync() => transaction.DisposeAsync();
    }
}
