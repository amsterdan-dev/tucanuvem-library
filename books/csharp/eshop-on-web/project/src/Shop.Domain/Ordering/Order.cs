namespace Shop.Domain.Ordering;

public enum OrderStatus { AwaitingPayment, Paid, Cancelled }

public sealed class Cart
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public required string OwnerKey { get; init; }
    public List<CartLine> Items { get; } = [];
}

public sealed class CartLine
{
    public int ProductId { get; init; }
    public int Quantity { get; set; }
}

public sealed class Order
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public required Guid BuyerId { get; init; }
    public required Guid RequestId { get; init; }
    public required string Recipient { get; init; }
    public required string Street { get; init; }
    public required string City { get; init; }
    public required string PostalCode { get; init; }
    public required DateTimeOffset PlacedAt { get; init; }
    public const string CheckoutCurrency = "USD";
    public string Currency { get; init; } = CheckoutCurrency;
    public OrderStatus Status { get; private set; }
    public List<OrderLine> Items { get; } = [];
    public decimal Total => Items.Sum(item => item.UnitPrice * item.Quantity);

    public bool MarkPaid()
    {
        if (Status == OrderStatus.Cancelled) return false;
        Status = OrderStatus.Paid;
        return true;
    }

    public bool Cancel()
    {
        if (Status == OrderStatus.Paid) return false;
        Status = OrderStatus.Cancelled;
        return true;
    }
}

public sealed class OrderLine
{
    public int ProductId { get; init; }
    public required string Name { get; init; }
    public decimal UnitPrice { get; init; }
    public int Quantity { get; init; }
}

public static class CartLimits
{
    public const int QuantityPerProduct = 20;
    public const int DistinctProducts = 50;
}
