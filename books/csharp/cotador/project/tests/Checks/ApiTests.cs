using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Freight;
using Xunit;

public class ApiTests
{
    private sealed class Host : WebApplicationFactory<Program>
    {
        private readonly string path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}.db");
        protected override void ConfigureWebHost(IWebHostBuilder builder) =>
            builder.UseSetting("LedgerPath", path);

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (disposing) File.Delete(path);
        }
    }

    [Theory]
    [InlineData(0, "cidade", 400)]
    [InlineData(800, "fora", 400)]
    [InlineData(19845, "serra", 422)]
    [InlineData(30000, "serra", 422)]
    public async Task ExplicaRecusa(int grams, string zone, int expected)
    {
        using var host = new Host();
        using var client = host.CreateClient();
        using var reply = await client.PostAsJsonAsync("/cotacoes", new { grams, zone },
            TestContext.Current.CancellationToken);
        Assert.Equal(expected, (int)reply.StatusCode);
        using var scope = host.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<Ledger>();
        Assert.Empty(db.Quotes.ToList());
        Assert.Empty(db.Dispatches.ToList());
    }

    [Theory]
    [InlineData(10000, "cidade", "norte", 9420)]
    [InlineData(10001, "cidade", "sul", 5850)]
    [InlineData(19844, "serra", "serra", 3900)]
    public async Task CaminhoDoPacote(int grams, string zone, string carrier, int cents)
    {
        using var host = new Host();
        using var client = host.CreateClient();
        var ct = TestContext.Current.CancellationToken;
        using var response = await client.PostAsJsonAsync("/cotacoes", new { grams, zone }, ct);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<JsonElement>(ct);
        var id = created.GetProperty("id").GetGuid();
        Assert.NotEqual(Guid.Empty, id);
        Assert.Equal($"/cotacoes/{id}", response.Headers.Location?.ToString());
        var stored = await client.GetFromJsonAsync<JsonElement>(response.Headers.Location, ct);
        foreach (var item in new[] { created, stored })
        {
            Assert.Equal(id, item.GetProperty("id").GetGuid());
            Assert.Equal(carrier, item.GetProperty("carrier").GetString());
            Assert.Equal(cents, item.GetProperty("cents").GetInt32());
            Assert.Equal("Pending", item.GetProperty("status").GetString());
        }
    }

    [Fact]
    public async Task DoPrecoAEntrega()
    {
        var ct = TestContext.Current.CancellationToken;
        using var host = new Host();
        using var client = host.CreateClient();
        var order = new { grams = 10001, zone = "serra" };
        using var created = await client.PostAsJsonAsync("/cotacoes", order, ct);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var path = created.Headers.Location!.ToString();
        var first = await client.GetFromJsonAsync<JsonElement>(path, ct);
        Assert.Equal(2859, first.GetProperty("cents").GetInt32());
        Assert.Equal("Pending", first.GetProperty("status").GetString());

        var id = first.GetProperty("id").GetGuid();
        using var typo = await client.PostAsync(path + "/acietar", null, ct);
        Assert.Equal(HttpStatusCode.NotFound, typo.StatusCode);
        var pending = await client.GetFromJsonAsync<JsonElement>(path, ct);
        Assert.Equal("Pending", pending.GetProperty("status").GetString());
        using (var scope = host.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<Ledger>();
            Assert.Empty(db.Dispatches.ToList());
        }

        int DispatchId()
        {
            using var scope = host.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<Ledger>();
            var dispatch = Assert.Single(db.Dispatches.ToList());
            Assert.Equal(id, dispatch.QuoteId);
            return dispatch.Id;
        }

        using var ok = await client.PostAsync(path + "/aceitar", null, ct);
        Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
        var dispatchId = DispatchId();
        using var again = await client.PostAsync(path + "/aceitar", null, ct);
        Assert.Equal(HttpStatusCode.OK, again.StatusCode);
        Assert.Equal(dispatchId, DispatchId());
        using var reverse = await client.PostAsync(path + "/recusar", null, ct);
        Assert.Equal(HttpStatusCode.Conflict, reverse.StatusCode);
        Assert.Equal(dispatchId, DispatchId());
        var last = await client.GetFromJsonAsync<JsonElement>(path, ct);
        Assert.Equal("Accepted", last.GetProperty("status").GetString());
        Assert.Equal(2859, last.GetProperty("cents").GetInt32());
    }
}
