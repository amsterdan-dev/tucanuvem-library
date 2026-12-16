using Shop.Domain.Ordering;

namespace Shop.Api.Ordering;

public sealed record SetQuantity(int Quantity);
public sealed record CartItem(int ProductId, string Name, string Image, decimal UnitPrice, int Quantity, bool Available);
public sealed record BasketView(IReadOnlyList<CartItem> Items, decimal Total, string Currency);
public sealed record LineView(int ProductId, string Name, decimal UnitPrice, int Quantity);
public sealed record OrderView(Guid Id, string Status, DateTimeOffset PlacedAt, string Recipient, string Street,
    string City, string PostalCode, decimal Total, string Currency, IReadOnlyList<LineView> Items)
{
    internal static OrderView From(Order order) => new(order.Id, order.Status.ToString(), order.PlacedAt,
        order.Recipient, order.Street, order.City, order.PostalCode, order.Total, order.Currency,
        order.Items.OrderBy(x => x.ProductId).Select(x => new LineView(x.ProductId, x.Name, x.UnitPrice, x.Quantity)).ToArray());
}
