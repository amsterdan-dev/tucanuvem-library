using Microsoft.EntityFrameworkCore;
using Shop.Api.Persistence;
using Shop.Domain.Catalog;

namespace Shop.Api.Catalog;

public sealed record CatalogItem(int Id, string Name, string Description, string Category, string Brand,
    string Image, decimal Price, int Available, bool Active, Guid Revision);
public sealed record CatalogPage(IReadOnlyList<CatalogItem> Items, int Count, int Page, int PageSize,
    IReadOnlyList<string> Categories, IReadOnlyList<string> Brands);
public sealed record ProductInput(string? Name, string? Description, string? Category, string? Brand,
    string? Image, decimal Price, int Available, bool Active, Guid? Revision);

internal static class CatalogEndpoints
{
    public static void MapCatalog(this RouteGroupBuilder api)
    {
        var catalog = api.MapGroup("/catalog").WithTags("Catálogo");
        catalog.MapGet("/", (ShopDb db, string? q, string? category, string? brand, int? page, CancellationToken ct) =>
            List(db, q, category, brand, page, includeInactive: false, ct)).WithName("getCatalog").ShopProblems();
        catalog.MapGet("/{id:int}", async (int id, ShopDb db, CancellationToken ct) =>
            View(await db.Products.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id && x.Active, ct)
                ?? throw HttpErrors.Missing("Produto não encontrado."))).WithName("getProduct").ShopProblems();

        var admin = api.MapGroup("/admin/catalog").WithTags("Administração").RequireAuthorization("ManageCatalog");
        admin.MapGet("/", (ShopDb db, int? page, CancellationToken ct) =>
            List(db, null, null, null, page, includeInactive: true, ct)).WithName("getAdminCatalog").ShopProblems();
        admin.MapPost("/", (ProductInput input, ShopDb db, CancellationToken ct) =>
            Save(db, null, input, ct)).WithName("createProduct").ShopProblems();
        admin.MapPut("/{id:int}", (int id, ProductInput input, ShopDb db, CancellationToken ct) =>
            Save(db, id, input, ct)).WithName("updateProduct").ShopProblems();
    }

    private static async Task<CatalogPage> List(ShopDb db, string? q, string? category, string? brand,
        int? page, bool includeInactive, CancellationToken ct)
    {
        const int pageSize = 12;
        var number = Math.Clamp(page ?? 1, 1, 10_000);
        var visible = db.Products.AsNoTracking().Where(x => includeInactive || x.Active);
        var query = visible;
        if (!string.IsNullOrWhiteSpace(q))
        {
            if (q.Length > 120) throw HttpErrors.Invalid("A busca aceita até 120 caracteres.");
            var pattern = "%" + q.Trim().Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_") + "%";
            query = query.Where(x => EF.Functions.ILike(x.Name, pattern, "\\"));
        }
        if (!string.IsNullOrWhiteSpace(category)) query = query.Where(x => x.Category == category);
        if (!string.IsNullOrWhiteSpace(brand)) query = query.Where(x => x.Brand == brand);
        var count = await query.CountAsync(ct);
        var items = (await query.OrderBy(x => x.Id).Skip((number - 1) * pageSize).Take(pageSize).ToListAsync(ct)).Select(View).ToArray();
        var categories = await visible.Select(x => x.Category).Distinct().Order().ToArrayAsync(ct);
        var brands = await visible.Select(x => x.Brand).Distinct().Order().ToArrayAsync(ct);
        return new(items, count, number, pageSize, categories, brands);
    }

    private static async Task<CatalogItem> Save(ShopDb db, int? id, ProductInput input, CancellationToken ct)
    {
        var name = Required(input.Name, 120);
        var description = Required(input.Description, 1500);
        var category = Required(input.Category, 80);
        var brand = Required(input.Brand, 80);
        var image = Required(input.Image, 250);
        if (!image.StartsWith("/catalog/", StringComparison.Ordinal) || image["/catalog/".Length..].Length == 0 ||
            image["/catalog/".Length..].Any(c => !char.IsAsciiLetterOrDigit(c) && c is not ('.' or '-' or '_')) ||
            !(image.EndsWith(".png") || image.EndsWith(".webp") || image.EndsWith(".jpg")))
            throw HttpErrors.Invalid("Selecione uma imagem do catálogo fornecida com a loja.");
        if (input.Price is < 0 or > 9_999_999_999.99m || decimal.Round(input.Price, 2) != input.Price || input.Available < 0)
            throw HttpErrors.Invalid("Informe preço e estoque válidos.");
        var product = id is null
            ? new Product { Name = name, Description = description, Category = category, Brand = brand, Image = image }
            : await db.Products.SingleOrDefaultAsync(x => x.Id == id, ct) ?? throw HttpErrors.Missing("Produto não encontrado.");
        if (id is null) db.Products.Add(product);
        else if (product.Revision != input.Revision) throw HttpErrors.Conflict("O produto mudou. Recarregue antes de salvar.");
        // Returning reserved stock can raise the balance above the replenishment limit.
        if (input.Available > Math.Max(1_000_000, product.Available))
            throw HttpErrors.Invalid("O saldo acima de um milhão não pode ser aumentado pela administração.");
        product.Name = name;
        product.Description = description;
        product.Category = category;
        product.Brand = brand;
        product.Image = image;
        product.Price = input.Price;
        product.Available = input.Available;
        product.Active = input.Active;
        product.Revision = Guid.NewGuid();
        await db.SaveChangesAsync(ct);
        return View(product);
    }

    private static string Required(string? value, int max) =>
        !string.IsNullOrWhiteSpace(value) && value.Trim().Length <= max ? value.Trim()
            : throw HttpErrors.Invalid($"Preencha o campo com até {max} caracteres.");

    private static CatalogItem View(Product product) => new(product.Id, product.Name, product.Description, product.Category,
        product.Brand, product.Image, product.Price, product.Available, product.Active, product.Revision);
}
