using Shop.Application.Checkout;
using Shop.Domain.Catalog;
using Shop.Domain.Ordering;

namespace Shop.Tests;

public sealed class PlaceOrderTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;
    private static readonly Guid Buyer = Guid.NewGuid();
    private static readonly CheckoutInput Input = new(Guid.NewGuid(), "Buyer", "Rua 1", "São Paulo", "01200-000",
        [new(1, 2, 10m), new(2, 1, 10m)]);

    [Fact]
    public async Task RepeatingTheAttemptReusesTheOrderWithoutReservingAgain()
    {
        var store = new MemoryCheckout();
        var service = new PlaceOrder(store, TimeProvider.System);
        var order = await service.Execute(Buyer, Input, Ct);
        var repeated = await service.Execute(Buyer, Input, Ct);
        var rejection = await Assert.ThrowsAsync<CheckoutRejected>(() =>
            service.Execute(Buyer, Input with { Street = "Outro endereço" }, Ct));

        Assert.Same(order, repeated);
        Assert.Equal(CheckoutIssue.AttemptConflict, rejection.Issue);
        var changed = await Assert.ThrowsAsync<CheckoutRejected>(() =>
            service.Execute(Buyer, Input with { ConfirmedItems = [new(1, 1, 10m)] }, Ct));
        Assert.Equal(CheckoutIssue.AttemptConflict, changed.Issue);
        Assert.Equal(new[] { 1, 2 }, store.Reservations);
        Assert.Equal(1, store.Commits);
        Assert.Equal(30m, order.Total);
    }

    [Fact]
    public async Task AnUnavailableItemDisposesTheTransactionWithoutCommitting()
    {
        var store = new MemoryCheckout { Unavailable = 2 };
        var service = new PlaceOrder(store, TimeProvider.System);
        var rejection = await Assert.ThrowsAsync<CheckoutRejected>(() => service.Execute(Buyer, Input, Ct));

        Assert.Equal(CheckoutIssue.InsufficientStock, rejection.Issue);
        Assert.Equal(new[] { 1, 2 }, store.Reservations);
        Assert.Equal(0, store.Commits);
        Assert.Equal(1, store.Disposals);
    }

    private sealed class MemoryCheckout : ICheckoutStore, ICheckoutTransaction
    {
        private Order? order;
        public List<int> Reservations { get; } = [];
        public int? Unavailable { get; init; }
        public int Commits { get; private set; }
        public int Disposals { get; private set; }

        public Task<ICheckoutTransaction> Begin(Guid buyerId, CancellationToken ct) =>
            Task.FromResult<ICheckoutTransaction>(this);

        public Task<Order?> FindAttempt(Guid buyerId, Guid requestId, CancellationToken ct) =>
            Task.FromResult(order?.BuyerId == buyerId && order.RequestId == requestId ? order : null);

        public Task<Order?> FindAttempt(Guid requestId, CancellationToken ct) =>
            FindAttempt(Buyer, requestId, ct);

        public Task<Cart?> FindCart(CancellationToken ct) => Task.FromResult<Cart?>(new()
        {
            OwnerKey = "buyer",
            Items = { new CartLine { ProductId = 2, Quantity = 1 }, new CartLine { ProductId = 1, Quantity = 2 } }
        });

        public Task<IReadOnlyList<Product>> LockProducts(int[] productIds, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<Product>>(productIds.Select(id => new Product
            {
                Id = id, Name = "Produto", Description = "Produto", Category = "Categoria", Brand = "Marca", Image = "/",
                Price = 10m
            }).ToArray());

        public Task<bool> Reserve(int productId, int quantity, CancellationToken ct)
        {
            Reservations.Add(productId);
            return Task.FromResult(productId != Unavailable);
        }

        public Task Commit(Order saved, Cart cart, CancellationToken ct)
        {
            order = saved;
            Commits++;
            return Task.CompletedTask;
        }

        public ValueTask DisposeAsync()
        {
            Disposals++;
            return ValueTask.CompletedTask;
        }
    }
}
