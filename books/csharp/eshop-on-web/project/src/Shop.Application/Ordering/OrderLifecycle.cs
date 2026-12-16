using Shop.Domain.Ordering;

namespace Shop.Application.Ordering;

public enum OrderIssue { NotFound, Conflict }

public sealed class OrderRejected(OrderIssue issue, string message) : Exception(message)
{
    public OrderIssue Issue { get; } = issue;
}

public sealed class OrderLifecycle(IOrderStore store, TimeProvider clock)
{
    private static readonly TimeSpan Hold = TimeSpan.FromMinutes(30);

    public Task<IReadOnlyList<OrderKey>> FindExpired(CancellationToken ct) =>
        store.FindExpired(clock.GetUtcNow() - Hold, ct);

    public async Task<Order> Pay(OrderKey key, CancellationToken ct)
    {
        await using var transaction = await store.Begin(key, ct);
        var order = RequireOrder(transaction);
        if (order.Status == OrderStatus.Paid) return order;

        var now = clock.GetUtcNow();
        if (IsExpired(order, now))
            throw new OrderRejected(OrderIssue.Conflict, "A reserva expirou.");
        if (!order.MarkPaid())
            throw new OrderRejected(OrderIssue.Conflict, "O pedido foi cancelado.");

        await transaction.QueueReceipt(now, ct);
        await transaction.Commit(ct);
        return order;
    }

    public async Task<Order> Cancel(OrderKey key, CancellationToken ct)
    {
        await using var transaction = await store.Begin(key, ct);
        var order = RequireOrder(transaction);
        if (order.Status == OrderStatus.Cancelled) return order;
        if (!order.Cancel())
            throw new OrderRejected(OrderIssue.Conflict, "O pedido pago precisa de um fluxo de estorno.");

        await ReleaseAndCommit(transaction, order, ct);
        return order;
    }

    public async Task Expire(OrderKey key, CancellationToken ct)
    {
        await using var transaction = await store.Begin(key, ct);
        if (transaction.Order is not { } order || !IsExpired(order, clock.GetUtcNow())) return;

        order.Cancel();
        await ReleaseAndCommit(transaction, order, ct);
    }

    private static bool IsExpired(Order order, DateTimeOffset now) =>
        order.Status == OrderStatus.AwaitingPayment && order.PlacedAt <= now - Hold;

    private static Order RequireOrder(IOrderTransaction transaction) =>
        transaction.Order ?? throw new OrderRejected(OrderIssue.NotFound, "Pedido não encontrado.");

    private static async Task ReleaseAndCommit(IOrderTransaction transaction, Order order, CancellationToken ct)
    {
        foreach (var item in order.Items.OrderBy(line => line.ProductId))
            await transaction.Release(item.ProductId, item.Quantity, ct);
        await transaction.Commit(ct);
    }
}
