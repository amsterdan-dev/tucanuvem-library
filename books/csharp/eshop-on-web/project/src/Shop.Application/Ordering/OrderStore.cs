using Shop.Domain.Ordering;

namespace Shop.Application.Ordering;

public sealed record OrderKey(Guid BuyerId, Guid OrderId);

public interface IOrderStore
{
    Task<IOrderTransaction> Begin(OrderKey key, CancellationToken ct);
    Task<IReadOnlyList<OrderKey>> FindExpired(DateTimeOffset cutoff, CancellationToken ct);
}

public interface IOrderTransaction : IAsyncDisposable
{
    Order? Order { get; }
    Task Release(int productId, int quantity, CancellationToken ct);
    Task QueueReceipt(DateTimeOffset availableAt, CancellationToken ct);
    Task Commit(CancellationToken ct);
}
