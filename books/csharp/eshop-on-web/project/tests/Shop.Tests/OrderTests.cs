using Shop.Domain.Ordering;

namespace Shop.Tests;

public sealed class OrderTests
{
    [Fact]
    public void TotalUsesSnapshotPrices()
    {
        var order = NewOrder();
        order.Items.Add(new() { ProductId = 1, Name = "Caneca", UnitPrice = 8.50m, Quantity = 2 });
        order.Items.Add(new() { ProductId = 2, Name = "Camiseta", UnitPrice = 12m, Quantity = 1 });
        Assert.Equal(29m, order.Total);
    }

    [Fact]
    public void PaidAndCancelledAreTerminalStates()
    {
        var paid = NewOrder();
        var cancelled = NewOrder();
        Assert.True(paid.MarkPaid());
        Assert.True(paid.MarkPaid());
        Assert.False(paid.Cancel());
        Assert.True(cancelled.Cancel());
        Assert.True(cancelled.Cancel());
        Assert.False(cancelled.MarkPaid());
    }

    private static Order NewOrder() => new()
    {
        BuyerId = Guid.NewGuid(), RequestId = Guid.NewGuid(), Recipient = "Cliente", Street = "Rua",
        City = "Cidade", PostalCode = "00000", PlacedAt = DateTimeOffset.UnixEpoch
    };
}
