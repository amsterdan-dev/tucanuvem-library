using System.Net;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Shipping;
using Xunit;

public class SnapshotTests
{
    [Fact]
    public async Task BalcaoRecebeUmaCotacaoEmCentavos()
    {
        var clock = new FakeTimeProvider(DateTimeOffset.UnixEpoch);
        await using var factory = new WebApplicationFactory<Desk>();
        await using var server = factory.WithWebHostBuilder(b =>
            b.ConfigureTestServices(s => s.AddSingleton<TimeProvider>(clock)));
        using var http = server.CreateClient();
        var ct = TestContext.Current.CancellationToken;
        using var response = await http.PostAsync("/cotacoes/501", null, ct);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var actual = JsonNode.Parse(await response.Content.ReadAsStringAsync(ct))!.AsObject();

        var id = actual["id"]!.GetValue<Guid>();
        Assert.NotEqual(Guid.Empty, id);
        Assert.Equal($"/cotacoes/{id}", response.Headers.Location?.OriginalString);
        actual["id"] = "<cotacao>";

        var approved = JsonNode.Parse("""
            {
              "id": "<cotacao>",
              "grams": 501,
              "cents": 1440,
              "expiresAt": "1970-01-01T00:10:00+00:00"
            }
            """);
        Assert.True(JsonNode.DeepEquals(approved, actual),
            $"Aprovado {approved}{Environment.NewLine}Recebido {actual}");
    }
}
