using Shop.Domain.Ordering;

namespace Shop.Application.Checkout;

public sealed record CheckoutLine(int ProductId, int Quantity, decimal UnitPrice, string? Name = null);
public sealed record CheckoutInput(Guid RequestId, string? Recipient, string? Street, string? City, string? PostalCode,
    CheckoutLine[] ConfirmedItems);
public sealed record CheckoutSummaryLine(int ProductId, string Name, decimal UnitPrice, int Quantity);
public sealed record CheckoutSummary(IReadOnlyList<CheckoutSummaryLine> Items, decimal Total, string Currency);

public enum CheckoutIssue { InvalidInput, AttemptConflict, SummaryChanged, InsufficientStock }

public sealed class CheckoutRejected(CheckoutIssue issue, string message, CheckoutSummary? summary = null) : Exception(message)
{
    public CheckoutIssue Issue { get; } = issue;
    public CheckoutSummary? Summary { get; } = summary;
}

public sealed class PlaceOrder(ICheckoutStore store, TimeProvider clock)
{
    public Task<Order?> FindAttempt(Guid buyerId, Guid requestId, CancellationToken ct) =>
        store.FindAttempt(buyerId, requestId, ct);

    public async Task<Order> Execute(Guid buyerId, CheckoutInput input, CancellationToken ct)
    {
        if (input.RequestId == Guid.Empty)
            throw new CheckoutRejected(CheckoutIssue.InvalidInput, "Informe o identificador da tentativa.");
        var recipient = Required(input.Recipient, 120);
        var street = Required(input.Street, 220);
        var city = Required(input.City, 100);
        var postalCode = Required(input.PostalCode, 24);
        if (input.ConfirmedItems is not { Length: > 0 and <= CartLimits.DistinctProducts } ||
            input.ConfirmedItems.Any(line => line is null || line.ProductId <= 0 ||
                line.Quantity is < 1 or > CartLimits.QuantityPerProduct || line.UnitPrice < 0) ||
            input.ConfirmedItems.Select(line => line.ProductId).Distinct().Count() != input.ConfirmedItems.Length)
            throw new CheckoutRejected(CheckoutIssue.InvalidInput, "Confirme os itens, as quantidades e os preços do resumo.");
        var confirmed = input.ConfirmedItems.OrderBy(line => line.ProductId).ToArray();

        await using var transaction = await store.Begin(buyerId, ct);
        if (await transaction.FindAttempt(input.RequestId, ct) is { } existing)
        {
            if (existing.Recipient != recipient || existing.Street != street || existing.City != city ||
                existing.PostalCode != postalCode || !Matches(confirmed, existing.Items))
                throw new CheckoutRejected(CheckoutIssue.AttemptConflict, "Esse identificador já foi usado com outro resumo ou endereço.");
            return existing;
        }

        var cart = await transaction.FindCart(ct);
        if (cart is null || cart.Items.Count == 0)
            throw SummaryChanged([]);

        var products = (await transaction.LockProducts(cart.Items.Select(line => line.ProductId).ToArray(), ct))
            .ToDictionary(product => product.Id);
        var items = cart.Items.OrderBy(line => line.ProductId).Select(line =>
        {
            var product = products[line.ProductId];
            return new OrderLine { ProductId = line.ProductId, Name = product.Name, UnitPrice = product.Price, Quantity = line.Quantity };
        }).ToArray();
        if (!Matches(confirmed, items)) throw SummaryChanged(items);

        var order = new Order
        {
            BuyerId = buyerId, RequestId = input.RequestId, PlacedAt = clock.GetUtcNow(),
            Recipient = recipient, Street = street, City = city, PostalCode = postalCode
        };
        foreach (var item in items)
        {
            if (!await transaction.Reserve(item.ProductId, item.Quantity, ct))
                throw new CheckoutRejected(CheckoutIssue.InsufficientStock, $"Estoque insuficiente para o produto {item.ProductId}.");
            order.Items.Add(item);
        }
        await transaction.Commit(order, cart, ct);
        return order;
    }

    private static bool Matches(CheckoutLine[] confirmed, IEnumerable<OrderLine> actual)
    {
        var ordered = actual.OrderBy(line => line.ProductId).ToArray();
        // Older clients sent only the product ID, quantity and unit price.
        return confirmed.Length == ordered.Length && confirmed.Zip(ordered).All(pair =>
            pair.First.ProductId == pair.Second.ProductId && pair.First.Quantity == pair.Second.Quantity &&
            pair.First.UnitPrice == pair.Second.UnitPrice &&
            (pair.First.Name is null || pair.First.Name == pair.Second.Name));
    }

    private static CheckoutRejected SummaryChanged(IReadOnlyList<OrderLine> items) =>
        new(CheckoutIssue.SummaryChanged, "O resumo mudou. Confira os itens e o total antes de confirmar novamente.",
            new(items.Select(line => new CheckoutSummaryLine(line.ProductId, line.Name, line.UnitPrice, line.Quantity)).ToArray(),
                items.Sum(line => line.UnitPrice * line.Quantity), Order.CheckoutCurrency));

    private static string Required(string? value, int max)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Trim().Length > max)
            throw new CheckoutRejected(CheckoutIssue.InvalidInput, "Preencha o endereço de entrega com valores válidos.");
        return value.Trim();
    }
}
