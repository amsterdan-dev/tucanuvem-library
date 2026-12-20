using Microsoft.EntityFrameworkCore;
using Shop.Api.Persistence;

namespace Shop.Api.Catalog;

internal sealed class MissingReservedProduct() : InvalidOperationException("Reserved product disappeared.");

internal sealed class CatalogStock(ShopDb db)
{
    public async Task<bool> Reserve(int productId, int quantity, CancellationToken ct)
    {
        EnsureTransaction();
        var affected = await db.Products
            .Where(x => x.Id == productId && x.Active && x.Available >= quantity)
            .ExecuteUpdateAsync(product => product
                .SetProperty(x => x.Available, x => x.Available - quantity)
                .SetProperty(x => x.Revision, Guid.NewGuid()), ct);
        return affected == 1;
    }

    public async Task Release(int productId, int quantity, CancellationToken ct)
    {
        EnsureTransaction();
        var affected = await db.Products.Where(x => x.Id == productId)
            .ExecuteUpdateAsync(product => product
                .SetProperty(x => x.Available, x => x.Available + quantity)
                .SetProperty(x => x.Revision, Guid.NewGuid()), ct);
        if (affected != 1) throw new MissingReservedProduct();
    }

    private void EnsureTransaction()
    {
        if (db.Database.CurrentTransaction is null)
            throw new InvalidOperationException("Stock changes must participate in the order transaction.");
    }
}
