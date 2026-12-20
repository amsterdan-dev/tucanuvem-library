using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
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

        for (int i = 0; i < 2; i++)
        {
            using var ok = await client.PostAsync(path + "/aceitar", null, ct);
            Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
        }
        using var reverse = await client.PostAsync(path + "/recusar", null, ct);
        Assert.Equal(HttpStatusCode.Conflict, reverse.StatusCode);
        var last = await client.GetFromJsonAsync<JsonElement>(path, ct);
        Assert.Equal("Accepted", last.GetProperty("status").GetString());
        Assert.Equal(2859, last.GetProperty("cents").GetInt32());
    }
}
