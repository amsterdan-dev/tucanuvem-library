using Shop.Domain.Catalog;
using Shop.Domain.Ordering;

namespace Shop.Application.Checkout;

public interface ICheckoutStore
{
    Task<Order?> FindAttempt(Guid buyerId, Guid requestId, CancellationToken ct);
    Task<ICheckoutTransaction> Begin(Guid buyerId, CancellationToken ct);
}

public interface ICheckoutTransaction : IAsyncDisposable
{
    Task<Order?> FindAttempt(Guid requestId, CancellationToken ct);
    Task<Cart?> FindCart(CancellationToken ct);
    Task<IReadOnlyList<Product>> LockProducts(int[] productIds, CancellationToken ct);
    Task<bool> Reserve(int productId, int quantity, CancellationToken ct);
    Task Commit(Order order, Cart cart, CancellationToken ct);
}
