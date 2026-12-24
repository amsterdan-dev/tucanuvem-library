using Shop.Application.Checkout;
using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Buffers.Binary;
using Shop.Api.Accounts;
using Shop.Api.Catalog;
using Shop.Api.Ordering;

namespace Shop.Tests;

public sealed class ShopFlowTests(StoreFixture store) : IClassFixture<StoreFixture>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task MigrationsAndStorefrontProbesAreReady()
    {
        using var client = store.Client();
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/health/live", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/health/ready", Ct)).StatusCode);
        Assert.NotNull(await client.GetFromJsonAsync<CatalogPage>("/api/catalog", Ct));
    }

    [Fact]
    public async Task GuestCartMergesAndOrderUsesServerPriceWithOneIdempotentReservation()
    {
        var product = await store.ProductAsync();
        using var client = store.Client();
        using var secondBuyer = store.Client();
        await Quantity(client, product, 1);
        var email = await store.UserAsync();
        Assert.False((await StoreFixture.Login(client, email)).RequiresTwoFactor);
        await StoreFixture.Login(secondBuyer, await store.UserAsync());
        Assert.Single((await client.GetFromJsonAsync<BasketView>("/api/cart", Ct))!.Items);
        await store.PriceAndStockAsync(product, 14.50m, 2);

        var input = await StoreFixture.ConfirmCheckout(client, Ct);
        using var token = await client.GetAsync("/api/account/csrf", Ct);
        var csrf = (await token.Content.ReadFromJsonAsync<CsrfToken>(Ct))!.Token;
        var attempts = await Task.WhenAll(Checkout(client, input, csrf), Checkout(client, input, csrf));
        var first = await ReadOrder(attempts[0]);
        var repeated = await ReadOrder(attempts[1]);
        Assert.Equal(first.Id, repeated.Id);
        Assert.Equal(14.50m, first.Total);
        Assert.Equal(1, (await client.GetFromJsonAsync<CatalogItem>($"/api/catalog/{product}", Ct))!.Available);
        Assert.Empty((await client.GetFromJsonAsync<BasketView>("/api/cart", Ct))!.Items);
        Assert.Equal(HttpStatusCode.Conflict, (await StoreFixture.Mutate(client, HttpMethod.Post, "/api/orders", input with { City = "Outro município" })).StatusCode);

        Assert.Empty((await secondBuyer.GetFromJsonAsync<List<OrderView>>("/api/orders", Ct))!);
        Assert.Equal(HttpStatusCode.NotFound, (await secondBuyer.GetAsync($"/api/orders/{first.Id}", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await StoreFixture.Mutate(secondBuyer, HttpMethod.Post, $"/api/orders/{first.Id}/cancel")).StatusCode);
        await store.PriceAndStockAsync(product, 17m, 1);
        Assert.Equal(14.50m, (await client.GetFromJsonAsync<OrderView>($"/api/orders/{first.Id}", Ct))!.Total);
    }

    [Theory]
    [InlineData("price", 14.50)]
    [InlineData("name", 12)]
    [InlineData("quantity", 24)]
    [InlineData("product", 12)]
    [InlineData("empty", 0)]
    public async Task ChangedSummaryRequiresConfirmationBeforeAnyReservation(string change, double expectedTotal)
    {
        using var client = store.Client();
        await StoreFixture.Login(client, await store.UserAsync());
        var product = await store.ProductAsync(available: 3);
        await Quantity(client, product, 1);
        var displayed = await StoreFixture.ConfirmCheckout(client, Ct);
        var selectedProduct = product;

        switch (change)
        {
            case "name":
                await store.PriceAndStockAsync(product, 12m, 3, "Camiseta infantil");
                break;
            case "price":
                await store.PriceAndStockAsync(product, (decimal)expectedTotal, 3);
                break;
            case "quantity":
                await Quantity(client, product, 2);
                break;
            case "product":
                selectedProduct = await store.ProductAsync(available: 3);
                await Quantity(client, product, 0);
                await Quantity(client, selectedProduct, 1);
                break;
            case "empty":
                await Quantity(client, product, 0);
                break;
        }

        using var rejected = await StoreFixture.Mutate(client, HttpMethod.Post, "/api/orders", displayed);
        Assert.Equal(HttpStatusCode.Conflict, rejected.StatusCode);
        var refreshed = (await rejected.Content.ReadFromJsonAsync<CheckoutConflict>(Ct))?.Summary;
        Assert.NotNull(refreshed);
        Assert.Equal((decimal)expectedTotal, refreshed.Total);
        Assert.Empty((await client.GetFromJsonAsync<List<OrderView>>("/api/orders", Ct))!);
        Assert.Equal(3, (await client.GetFromJsonAsync<CatalogItem>($"/api/catalog/{product}", Ct))!.Available);

        if (change == "empty")
        {
            Assert.Empty(refreshed.Items);
            return;
        }

        var line = Assert.Single(refreshed.Items);
        Assert.Equal(selectedProduct, line.ProductId);
        if (change == "name") Assert.Equal("Camiseta infantil", line.Name);
        Assert.Equal(change == "quantity" ? 2 : 1, line.Quantity);
        Assert.Equal(3, (await client.GetFromJsonAsync<CatalogItem>($"/api/catalog/{selectedProduct}", Ct))!.Available);
        var confirmed = displayed with { RequestId = Guid.NewGuid(), ConfirmedItems = [new(line.ProductId, line.Quantity, line.UnitPrice, line.Name)] };
        var placed = await ReadOrder(await StoreFixture.Mutate(client, HttpMethod.Post, "/api/orders", confirmed));
        Assert.Equal(refreshed.Total, placed.Total);
        Assert.Equal(line.Name, Assert.Single(placed.Items).Name);
        Assert.Equal(3 - line.Quantity,
            (await client.GetFromJsonAsync<CatalogItem>($"/api/catalog/{selectedProduct}", Ct))!.Available);
    }

    [Fact]
    public async Task CheckoutAttemptCanOnlyBeRecoveredByItsBuyer()
    {
        var ct = TestContext.Current.CancellationToken;
        using var owner = store.Client();
        using var another = store.Client();
        await StoreFixture.Login(owner, await store.UserAsync());
        await StoreFixture.Login(another, await store.UserAsync());
        var product = await store.ProductAsync();
        using var set = await StoreFixture.Mutate(owner, HttpMethod.Put, $"/api/cart/items/{product}", new SetQuantity(1));
        set.EnsureSuccessStatusCode();
        var input = await StoreFixture.ConfirmCheckout(owner, ct);
        var key = input.RequestId;
        using var placed = await StoreFixture.Mutate(owner, HttpMethod.Post, "/api/orders", input);
        var original = (await placed.EnsureSuccessStatusCode().Content.ReadFromJsonAsync<OrderView>(ct))!;
        using var denied = await another.GetAsync($"/api/orders/attempts/{key}", ct);
        Assert.Equal(HttpStatusCode.NotFound, denied.StatusCode);
        var recovered = await owner.GetFromJsonAsync<OrderView>($"/api/orders/attempts/{key}", ct);
        Assert.Equal(original.Id, recovered!.Id);
    }

    [Fact]
    public async Task LastUnitAndCancellationAreConsistentUnderConcurrency()
    {
        var product = await store.ProductAsync(available: 1);
        using var first = store.Client();
        using var second = store.Client();
        await StoreFixture.Login(first, await store.UserAsync());
        await StoreFixture.Login(second, await store.UserAsync());
        await Quantity(first, product, 1);
        await Quantity(second, product, 1);
        var firstInput = await StoreFixture.ConfirmCheckout(first, Ct);
        var secondInput = await StoreFixture.ConfirmCheckout(second, Ct);
        var attempts = await Task.WhenAll(
            StoreFixture.Mutate(first, HttpMethod.Post, "/api/orders", firstInput),
            StoreFixture.Mutate(second, HttpMethod.Post, "/api/orders", secondInput));
        Assert.Single(attempts, x => x.StatusCode == HttpStatusCode.OK);
        Assert.Single(attempts, x => x.StatusCode == HttpStatusCode.Conflict);
        var winner = attempts[0].IsSuccessStatusCode ? first : second;
        var loser = winner == first ? second : first;
        var order = await ReadOrder(attempts.Single(x => x.IsSuccessStatusCode));
        Assert.Single((await loser.GetFromJsonAsync<BasketView>("/api/cart", Ct))!.Items);

        var cancellations = await Task.WhenAll(
            StoreFixture.Mutate(winner, HttpMethod.Post, $"/api/orders/{order.Id}/cancel"),
            StoreFixture.Mutate(winner, HttpMethod.Post, $"/api/orders/{order.Id}/cancel"));
        foreach (var response in cancellations) Assert.Equal("Cancelled", (await ReadOrder(response)).Status);
        Assert.Equal(1, (await first.GetFromJsonAsync<CatalogItem>($"/api/catalog/{product}", Ct))!.Available);

        var secondOrder = await ReadOrder(await StoreFixture.Mutate(loser, HttpMethod.Post, "/api/orders", await StoreFixture.ConfirmCheckout(loser, Ct)));
        var payment = await ReadOrder(await StoreFixture.Mutate(loser, HttpMethod.Post, $"/api/orders/{secondOrder.Id}/sandbox-payment"));
        Assert.Equal("Paid", payment.Status);
        Assert.Equal("Paid", (await ReadOrder(await StoreFixture.Mutate(loser, HttpMethod.Post, $"/api/orders/{secondOrder.Id}/sandbox-payment"))).Status);
        Assert.Equal(HttpStatusCode.Conflict,
            (await StoreFixture.Mutate(loser, HttpMethod.Post, $"/api/orders/{secondOrder.Id}/cancel")).StatusCode);
        Assert.Equal(0, (await first.GetFromJsonAsync<CatalogItem>($"/api/catalog/{product}", Ct))!.Available);
    }

    [Fact]
    public async Task CheckoutRollsBackEarlierReservationsIfAnItemIsUnavailable()
    {
        var first = await store.ProductAsync();
        var second = await store.ProductAsync();
        using var client = store.Client();
        await StoreFixture.Login(client, await store.UserAsync());
        await Quantity(client, first, 1);
        await Quantity(client, second, 1);
        await store.PriceAndStockAsync(second, 12, 0);

        Assert.Equal(HttpStatusCode.Conflict, (await StoreFixture.Mutate(client, HttpMethod.Post, "/api/orders", await StoreFixture.ConfirmCheckout(client, Ct))).StatusCode);
        Assert.Equal(2, (await client.GetFromJsonAsync<CatalogItem>($"/api/catalog/{first}", Ct))!.Available);
        Assert.Equal(2, (await client.GetFromJsonAsync<BasketView>("/api/cart", Ct))!.Items.Count);
        Assert.Empty((await client.GetFromJsonAsync<List<OrderView>>("/api/orders", Ct))!);
    }

    [Fact]
    public async Task BrokenReturnDoesNotStopTheNextExpiredOrder()
    {
        using var client = store.Client();
        await StoreFixture.Login(client, await store.UserAsync());
        async Task<Guid> Reserve(int product, int hours)
        {
            await Quantity(client, product, 1);
            var order = await ReadOrder(await StoreFixture.Mutate(client, HttpMethod.Post, "/api/orders",
                await StoreFixture.ConfirmCheckout(client, Ct)));
            await store.AgeOrder(order.Id, Ct, hours);
            return order.Id;
        }
        async Task Check(Guid id, int product, string status, int stock)
        {
            Assert.Equal(status, (await client.GetFromJsonAsync<OrderView>($"/api/orders/{id}", Ct))!.Status);
            Assert.Equal(stock, (await client.GetFromJsonAsync<CatalogItem>($"/api/catalog/{product}", Ct))!.Available);
        }
        // Fill an entire page with reservations whose stock cannot be returned yet.
        const int page = 100;
        var a = await store.ProductAsync(page, 9.87m);
        var b = await store.ProductAsync(1);
        var first = await Reserve(a, 3);
        for (var i = 1; i < page; i++)
            await Reserve(a, 3);
        var second = await Reserve(b, 2);
        await store.BlockReturn(true, Ct);
        try
        {
            await store.RunExpiry(Ct);
            await Check(first, a, "AwaitingPayment", 0);
            await Check(second, b, "Cancelled", 1);
        }
        finally { await store.BlockReturn(false, Ct); }
        await store.RunExpiry(Ct);
        await store.RunExpiry(Ct);
        await Check(first, a, "Cancelled", page);
        await Check(second, b, "Cancelled", 1);
    }

    [Fact]
    public async Task ExpiredReservationRejectsPaymentAndReturnsStockExactlyOnce()
    {
        var product = await store.ProductAsync(available: 1);
        using var client = store.Client();
        await StoreFixture.Login(client, await store.UserAsync());
        await Quantity(client, product, 1);
        var order = await ReadOrder(await StoreFixture.Mutate(client, HttpMethod.Post, "/api/orders", await StoreFixture.ConfirmCheckout(client, Ct)));
        await store.AgeOrder(order.Id, Ct);

        Assert.Equal(HttpStatusCode.Conflict,
            (await StoreFixture.Mutate(client, HttpMethod.Post, $"/api/orders/{order.Id}/sandbox-payment")).StatusCode);
        await Task.WhenAll(store.RunExpiry(Ct), store.RunExpiry(Ct));
        Assert.Equal("Cancelled", (await client.GetFromJsonAsync<OrderView>($"/api/orders/{order.Id}", Ct))!.Status);
        Assert.Equal(1, (await client.GetFromJsonAsync<CatalogItem>($"/api/catalog/{product}", Ct))!.Available);
    }

    [Fact]
    public async Task PaymentAndCancellationRaceHasOneWinner()
    {
        var product = await store.ProductAsync(available: 1);
        using var client = store.Client();
        await StoreFixture.Login(client, await store.UserAsync());
        await Quantity(client, product, 1);
        var order = await ReadOrder(await StoreFixture.Mutate(client, HttpMethod.Post, "/api/orders", await StoreFixture.ConfirmCheckout(client, Ct)));
        var race = await Task.WhenAll(
            StoreFixture.Mutate(client, HttpMethod.Post, $"/api/orders/{order.Id}/sandbox-payment"),
            StoreFixture.Mutate(client, HttpMethod.Post, $"/api/orders/{order.Id}/cancel"));
        Assert.Single(race, response => response.StatusCode == HttpStatusCode.OK);
        Assert.Single(race, response => response.StatusCode == HttpStatusCode.Conflict);
        var status = (await ReadOrder(race.Single(x => x.IsSuccessStatusCode))).Status;
        Assert.Equal(status == "Paid" ? 0 : 1, (await client.GetFromJsonAsync<CatalogItem>($"/api/catalog/{product}", Ct))!.Available);
    }

    [Fact]
    public async Task AdminWriteRequiresRoleAndMfaAndRejectsStaleCatalogUpdates()
    {
        var product = await store.ProductAsync();
        using var client = store.Client();
        using var ordinary = store.Client();
        await StoreFixture.Login(ordinary, await store.UserAsync());
        Assert.Equal(HttpStatusCode.Forbidden, (await ordinary.GetAsync("/api/admin/catalog", Ct)).StatusCode);
        var email = await store.UserAsync(admin: true);
        Assert.False((await StoreFixture.Login(client, email)).RequiresTwoFactor);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/admin/catalog", Ct)).StatusCode);
        var setup = await StoreFixture.Mutate(client, HttpMethod.Post, "/api/account/mfa/setup", new PasswordInput(StoreFixture.Password));
        var key = (await setup.EnsureSuccessStatusCode().Content.ReadFromJsonAsync<AuthenticatorView>(Ct))!.Key;
        var enabled = await StoreFixture.Mutate(client, HttpMethod.Post, "/api/account/mfa/enable", new CodeInput(Totp(key)));
        Assert.Equal(10, (await enabled.EnsureSuccessStatusCode().Content.ReadFromJsonAsync<RecoveryCodes>(Ct))!.Codes.Count);
        (await StoreFixture.Mutate(client, HttpMethod.Post, "/api/account/logout")).EnsureSuccessStatusCode();
        Assert.True((await StoreFixture.Login(client, email)).RequiresTwoFactor);
        (await StoreFixture.Mutate(client, HttpMethod.Post, "/api/account/mfa/login", new CodeInput(Totp(key)))).EnsureSuccessStatusCode();
        Assert.True((await client.GetFromJsonAsync<SessionView>("/api/account/session", Ct))!.MfaVerified);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/admin/catalog", Ct)).StatusCode);

        var item = (await client.GetFromJsonAsync<CatalogItem>($"/api/catalog/{product}", Ct))!;
        var change = new ProductInput(item.Name, item.Description, item.Category, item.Brand, item.Image, 20, 7, true, item.Revision);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await client.PutAsJsonAsync($"/api/admin/catalog/{product}", change, Ct)).StatusCode);
        (await StoreFixture.Mutate(client, HttpMethod.Put, $"/api/admin/catalog/{product}", change)).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Conflict,
            (await StoreFixture.Mutate(client, HttpMethod.Put, $"/api/admin/catalog/{product}", change)).StatusCode);

        // A cancelled reservation may add stock after an administrator has replenished it.
        await store.PriceAndStockAsync(product, 20m, 1_000_001);
        var returned = (await client.GetFromJsonAsync<CatalogItem>($"/api/catalog/{product}", Ct))!;
        var rename = change with { Name = "Nome corrigido", Available = returned.Available, Revision = returned.Revision };
        Assert.Equal(HttpStatusCode.BadRequest,
            (await StoreFixture.Mutate(client, HttpMethod.Put, $"/api/admin/catalog/{product}",
                rename with { Available = returned.Available + 1 })).StatusCode);
        (await StoreFixture.Mutate(client, HttpMethod.Put, $"/api/admin/catalog/{product}", rename)).EnsureSuccessStatusCode();
        var saved = (await client.GetFromJsonAsync<CatalogItem>($"/api/catalog/{product}", Ct))!;
        Assert.Equal(rename.Name, saved.Name);
        Assert.Equal(1_000_001, saved.Available);
    }

    private static async Task Quantity(HttpClient client, int product, int quantity) =>
        (await StoreFixture.Mutate(client, HttpMethod.Put, $"/api/cart/items/{product}", new SetQuantity(quantity))).EnsureSuccessStatusCode();

    private static async Task<HttpResponseMessage> Checkout(HttpClient client, CheckoutInput input, string token)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/orders") { Content = JsonContent.Create(input) };
        request.Headers.Add("X-CSRF", token);
        return await client.SendAsync(request, Ct);
    }

    private static async Task<OrderView> ReadOrder(HttpResponseMessage response)
    {
        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync(Ct));
        return (await response.Content.ReadFromJsonAsync<OrderView>(Ct))!;
    }

    private static string Totp(string secret)
    {
        const string alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";
        var key = new List<byte>();
        var buffer = 0;
        var count = 0;
        foreach (var character in secret)
        {
            buffer = (buffer << 5) | alphabet.IndexOf(character);
            count += 5;
            if (count < 8) continue;
            count -= 8;
            key.Add((byte)(buffer >> count));
        }
        Span<byte> counter = stackalloc byte[8];
        BinaryPrimitives.WriteInt64BigEndian(counter, DateTimeOffset.UtcNow.ToUnixTimeSeconds() / 30);
        var hash = HMACSHA1.HashData(key.ToArray(), counter);
        var offset = hash[^1] & 15;
        return ((BinaryPrimitives.ReadInt32BigEndian(hash.AsSpan(offset)) & int.MaxValue) % 1_000_000).ToString("D6");
    }
}
