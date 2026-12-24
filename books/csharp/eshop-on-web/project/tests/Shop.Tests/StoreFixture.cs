using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Shop.Api.Accounts;
using Shop.Api.Persistence;
using Shop.Api.Ordering;
using Shop.Api.Notifications;
using Microsoft.Extensions.Logging;
using Shop.Domain.Catalog;
using Shop.Application.Checkout;
using Testcontainers.PostgreSql;

namespace Shop.Tests;

public sealed class StoreFixture : IAsyncLifetime
{
    private PostgreSqlContainer? database;
    private WebApplicationFactory<Program> app = null!;
    public const string Password = "an independent test password";

    public async ValueTask InitializeAsync()
    {
        string connection;
        if (Environment.GetEnvironmentVariable("LAB_DB_KEY") is { Length: > 0 } key)
        {
            // Um banco por fixture, criado pelas migrations no cluster efêmero do Compose.
            connection = new Npgsql.NpgsqlConnectionStringBuilder
            {
                Host = "db", Username = "lab", Password = key, Database = $"teste_{Guid.NewGuid():N}"
            }.ConnectionString;
        }
        else
        {
            database = new PostgreSqlBuilder("postgres:18.7-alpine").Build();
            await database.StartAsync();
            connection = database.GetConnectionString();
        }
        app = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
            builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:Shop"] = connection, ["Shop:SandboxPayments"] = "true",
                ["Notifications:RunWorker"] = "false", ["Reservations:RunWorker"] = "false"
            }));
        });
        await using var scope = app.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<ShopDb>().Database.MigrateAsync();
    }

    public HttpClient Client() =>
        app.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

    public async Task<string> UserAsync(bool admin = false)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser<Guid>>>();
        var email = $"{Guid.NewGuid():N}@example.test";
        var user = new IdentityUser<Guid> { Id = Guid.NewGuid(), Email = email, UserName = email, EmailConfirmed = true };
        Assert.True((await users.CreateAsync(user, Password)).Succeeded);
        if (admin)
        {
            var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
            if (!await roles.RoleExistsAsync("CatalogAdmin"))
                Assert.True((await roles.CreateAsync(new() { Id = Guid.NewGuid(), Name = "CatalogAdmin" })).Succeeded);
            Assert.True((await users.AddToRoleAsync(user, "CatalogAdmin")).Succeeded);
        }
        return email;
    }

    public async Task<int> ProductAsync(int available = 2, decimal price = 12)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ShopDb>();
        var product = new Product
        {
            Name = "Camiseta de teste", Description = "Camiseta", Brand = "eShop",
            Category = "Camiseta", Image = "/catalog/1.png", Price = price, Available = available
        };
        db.Products.Add(product);
        await db.SaveChangesAsync();
        return product.Id;
    }

    public async Task PriceAndStockAsync(int id, decimal price, int available, string? name = null)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ShopDb>();
        var product = await db.Products.SingleAsync(x => x.Id == id);
        if (name is not null) product.Name = name;
        product.Price = price;
        product.Available = available;
        product.Revision = Guid.NewGuid();
        await db.SaveChangesAsync();
    }

    public async Task AgeOrder(Guid id, CancellationToken ct, int hours = 1)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ShopDb>();
        var order = await db.Orders.SingleAsync(x => x.Id == id, ct);
        db.Entry(order).Property(x => x.PlacedAt).CurrentValue = DateTimeOffset.UtcNow - TimeSpan.FromHours(hours);
        await db.SaveChangesAsync(ct);
    }

    internal async Task BlockReturn(bool block, CancellationToken ct)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ShopDb>();
        if (block)
            await db.Database.ExecuteSqlRawAsync("""
                ALTER TABLE products ADD CONSTRAINT lab_block_return
                CHECK ("Price" <> 9.87 OR "Available" = 0) NOT VALID
                """, ct);
        else
            await db.Database.ExecuteSqlRawAsync("ALTER TABLE products DROP CONSTRAINT lab_block_return", ct);
    }

    public Task RunExpiry(CancellationToken ct) =>
        app.Services.GetServices<IHostedService>().OfType<ReservationExpiry>().Single().ReleaseExpired(ct);

    internal async Task SetOutboxConstraint(bool block, CancellationToken ct)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ShopDb>();
        if (block)
            await db.Database.ExecuteSqlRawAsync(
                "ALTER TABLE order_notices ADD CONSTRAINT lab_block_notice CHECK (false) NOT VALID", ct);
        else
            await db.Database.ExecuteSqlRawAsync(
                "ALTER TABLE order_notices DROP CONSTRAINT lab_block_notice", ct);
    }

    internal async Task<int> NoticeCount(Guid order, CancellationToken ct)
    {
        await using var scope = app.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<ShopDb>().OrderNotices
            .CountAsync(x => x.OrderId == order, ct);
    }

    internal async Task<OrderNotice> Notice(Guid order, CancellationToken ct)
    {
        await using var scope = app.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<ShopDb>().OrderNotices.AsNoTracking()
            .SingleAsync(x => x.OrderId == order, ct);
    }

    internal async Task MakeNoticeDue(Guid order, bool abandoned, CancellationToken ct)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ShopDb>();
        var notice = await db.OrderNotices.SingleAsync(x => x.OrderId == order, ct);
        notice.AvailableAt = DateTimeOffset.UtcNow.AddMinutes(-3);
        if (abandoned)
        {
            notice.Lease ??= Guid.NewGuid();
            notice.LeaseUntil = DateTimeOffset.UtcNow.AddMinutes(-1);
        }
        await db.SaveChangesAsync(ct);
    }

    internal async Task<bool> DispatchOne(IShopMailer mail, CancellationToken ct,
        ILogger<OrderNoticeDispatcher>? logger = null)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var dispatcher = new OrderNoticeDispatcher(scope.ServiceProvider.GetRequiredService<ShopDb>(), mail,
            TimeProvider.System, logger ?? scope.ServiceProvider.GetRequiredService<ILogger<OrderNoticeDispatcher>>());
        return await dispatcher.DispatchOne(ct);
    }

    public static async Task<CheckoutInput> ConfirmCheckout(HttpClient client, CancellationToken ct)
    {
        var cart = (await client.GetFromJsonAsync<BasketView>("/api/cart", ct))!;
        return new(Guid.NewGuid(), "Cliente", "Rua do Exemplo, 12", "São Paulo", "01200-000",
            cart.Items.Select(item => new CheckoutLine(item.ProductId, item.Quantity, item.UnitPrice, item.Name)).ToArray());
    }

    public static async Task<HttpResponseMessage> Mutate(HttpClient client, HttpMethod method, string url, object? body = null)
    {
        var csrf = await client.GetFromJsonAsync<CsrfToken>("/api/account/csrf");
        using var request = new HttpRequestMessage(method, url);
        request.Headers.Add("X-CSRF", csrf!.Token);
        if (body is not null) request.Content = JsonContent.Create(body);
        return await client.SendAsync(request);
    }

    public static async Task<LoginView> Login(HttpClient client, string email)
    {
        using var response = await Mutate(client, HttpMethod.Post, "/api/account/login", new Credentials(email, Password));
        return (await response.EnsureSuccessStatusCode().Content.ReadFromJsonAsync<LoginView>())!;
    }

    public async ValueTask DisposeAsync()
    {
        if (app is not null) await app.DisposeAsync();
        if (database is not null) await database.DisposeAsync();
    }
}
