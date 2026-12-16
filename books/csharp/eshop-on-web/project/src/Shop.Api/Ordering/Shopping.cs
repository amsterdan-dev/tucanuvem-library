using Microsoft.EntityFrameworkCore;
using Shop.Api.Persistence;
using Shop.Domain.Ordering;

namespace Shop.Api.Ordering;

internal sealed class Shopping(ShopDb db)
{
    public async Task<BasketView> Basket(string owner, CancellationToken ct)
    {
        var items = await (from cart in db.Carts
            where cart.OwnerKey == owner
            from item in cart.Items
            join product in db.Products on item.ProductId equals product.Id
            orderby product.Id
            select new CartItem(product.Id, product.Name, product.Image, product.Price, item.Quantity,
                product.Active && product.Available >= item.Quantity)).ToListAsync(ct);
        return new(items, items.Sum(x => x.UnitPrice * x.Quantity), Order.CheckoutCurrency);
    }

    public async Task<BasketView> SetQuantity(string owner, int productId, int quantity, CancellationToken ct, bool increment = false)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        await TransactionLock.Acquire(db, owner, ct);
        var cart = await LoadCart(owner, ct);
        if (increment) quantity += cart?.Items.SingleOrDefault(x => x.ProductId == productId)?.Quantity ?? 0;
        if (quantity is < 0 or > CartLimits.QuantityPerProduct)
            throw HttpErrors.Invalid("Informe uma quantidade de 0 a 20.");
        if (quantity == 0)
        {
            if (cart?.Items.SingleOrDefault(x => x.ProductId == productId) is { } item)
                cart.Items.Remove(item);
        }
        else
        {
            var product = await db.Products.AsNoTracking().SingleOrDefaultAsync(x => x.Id == productId && x.Active, ct)
                ?? throw HttpErrors.Missing("Produto indisponível.");
            if (product.Available < quantity) throw HttpErrors.Conflict($"Estoque insuficiente para {product.Name}.");
            if (cart is null)
            {
                cart = new() { OwnerKey = owner };
                db.Carts.Add(cart);
            }
            if (cart.Items.SingleOrDefault(x => x.ProductId == productId) is { } item)
                item.Quantity = quantity;
            else
            {
                if (cart.Items.Count >= CartLimits.DistinctProducts) throw HttpErrors.Invalid("O carrinho aceita até 50 produtos diferentes.");
                cart.Items.Add(new() { ProductId = productId, Quantity = quantity });
            }
        }
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return await Basket(owner, ct);
    }

    public async Task MergeGuest(Guid buyer, string guestOwner, CancellationToken ct)
    {
        var owner = ShoppingSession.Account(buyer);
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        await TransactionLock.Acquire(db, owner, ct);
        await TransactionLock.Acquire(db, guestOwner, ct);
        var guest = await LoadCart(guestOwner, ct);
        if (guest is null) return;
        var cart = await LoadCart(owner, ct);
        if (cart is null)
        {
            cart = new() { OwnerKey = owner };
            db.Carts.Add(cart);
        }
        foreach (var line in guest.Items.OrderBy(x => x.ProductId))
        {
            if (cart.Items.SingleOrDefault(x => x.ProductId == line.ProductId) is { } existing)
                existing.Quantity = Math.Min(CartLimits.QuantityPerProduct, existing.Quantity + line.Quantity);
            else if (cart.Items.Count < CartLimits.DistinctProducts)
                cart.Items.Add(new() { ProductId = line.ProductId, Quantity = line.Quantity });
        }
        db.Carts.Remove(guest);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }

    public async Task<OrderView> Find(Guid buyer, Guid id, CancellationToken ct) => OrderView.From(
        await db.Orders.AsNoTracking().SingleOrDefaultAsync(x => x.BuyerId == buyer && x.Id == id, ct)
        ?? throw HttpErrors.Missing("Pedido não encontrado."));

    public async Task<List<OrderView>> Orders(Guid buyer, CancellationToken ct) =>
        (await db.Orders.AsNoTracking().Where(x => x.BuyerId == buyer)
            .OrderByDescending(x => x.PlacedAt).Take(50).ToListAsync(ct)).Select(OrderView.From).ToList();

    private Task<Cart?> LoadCart(string owner, CancellationToken ct) =>
        db.Carts.SingleOrDefaultAsync(x => x.OwnerKey == owner, ct);
}
