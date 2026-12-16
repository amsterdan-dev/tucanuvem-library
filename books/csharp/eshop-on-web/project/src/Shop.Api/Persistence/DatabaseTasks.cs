using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Shop.Domain.Catalog;

namespace Shop.Api.Persistence;

internal static class DatabaseTasks
{
    public static async Task Run(WebApplication app, string task)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var services = scope.ServiceProvider;
        var db = services.GetRequiredService<ShopDb>();
        if (task == "migrate")
        {
            await db.Database.MigrateAsync();
            return;
        }
        if (task == "seed-demo")
        {
            if (!app.Environment.IsDevelopment()) throw new InvalidOperationException("Demo seed requires Development.");
            if (await db.Products.AnyAsync()) return;
            (string Name, string Category, string Brand, decimal Price)[] products =
            [
                (".NET Bot Black Sweatshirt", "Moletom", ".NET", 19.50m),
                (".NET Black & White Mug", "Caneca", ".NET", 8.50m),
                ("Prism White T-Shirt", "Camiseta", "Prism", 12m),
                (".NET Foundation Sweatshirt", "Moletom", ".NET", 12m),
                ("Roslyn Red Sheet", "Adesivo", "Roslyn", 8.50m),
                (".NET Blue Sweatshirt", "Moletom", ".NET", 12m),
                ("Roslyn Red T-Shirt", "Camiseta", "Roslyn", 12m),
                ("Kudu Purple Sweatshirt", "Moletom", "Kudu", 8.50m),
                ("Cup<T> White Mug", "Caneca", "Cup<T>", 12m),
                (".NET Foundation Sheet", "Adesivo", ".NET", 12m),
                ("Cup<T> Sheet", "Adesivo", "Cup<T>", 8.50m),
                ("Prism White T-Shirt · Classic", "Camiseta", "Prism", 12m)
            ];
            db.Products.AddRange(products.Select((product, index) => new Product
            {
                Name = product.Name, Description = $"{product.Category} da coleção {product.Brand}.",
                Category = product.Category, Brand = product.Brand, Price = product.Price,
                Available = 20, Image = $"/catalog/{index + 1}.png"
            }));
            await db.SaveChangesAsync();
            return;
        }

        var config = app.Configuration;
        var email = config["Bootstrap:AdminEmail"];
        var password = config["Bootstrap:AdminPassword"];
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrEmpty(password))
            throw new InvalidOperationException("Set Bootstrap__AdminEmail and Bootstrap__AdminPassword.");
        var roles = services.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
        var users = services.GetRequiredService<UserManager<IdentityUser<Guid>>>();
        const string role = "CatalogAdmin";
        if (!await roles.RoleExistsAsync(role))
            Require(await roles.CreateAsync(new() { Id = Guid.NewGuid(), Name = role }));
        var user = await users.FindByEmailAsync(email);
        if (user is null)
        {
            user = new() { Id = Guid.NewGuid(), Email = email, UserName = email, EmailConfirmed = true };
            Require(await users.CreateAsync(user, password));
        }
        else if (!user.EmailConfirmed)
            throw new InvalidOperationException("The existing account must confirm its email before elevation.");
        if (!await users.IsInRoleAsync(user, role))
        {
            Require(await users.AddToRoleAsync(user, role));
            Require(await users.UpdateSecurityStampAsync(user));
        }
    }

    private static void Require(IdentityResult result)
    {
        if (!result.Succeeded) throw new InvalidOperationException(string.Join(" ", result.Errors.Select(x => x.Description)));
    }
}
