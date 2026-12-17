using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

public class ProvedorTests
{
    [Theory]
    [InlineData(true, 1)]
    [InlineData(false, 2)]
    public async Task ContaTentativasEEfeitos(bool chave, int esperado)
    {
        using var host = new WebApplicationFactory<Program>();
        using var http = host.CreateClient();
        var id = Guid.NewGuid();
        if (chave) http.DefaultRequestHeaders.Add("Idempotency-Key", id.ToString());
        var ct = TestContext.Current.CancellationToken;
        for (int i = 0; i < 2; i++)
        {
            using var r = await http.PostAsJsonAsync($"/envios/{id}", new Pedido("Pronto"), ct);
            r.EnsureSuccessStatusCode();
        }
        var h = await http.GetFromJsonAsync<Historico>($"/historico/{id}", ct);
        Assert.Equal(2, h!.Tentativas);
        Assert.Equal(esperado, h.Efeitos);
    }

    [Fact]
    public async Task RecusaTrocaDeConteudo()
    {
        using var host = new WebApplicationFactory<Program>();
        using var http = host.CreateClient();
        var ct = TestContext.Current.CancellationToken;
        var id = Guid.NewGuid();
        http.DefaultRequestHeaders.Add("Idempotency-Key", id.ToString());
        using var a = await http.PostAsJsonAsync($"/envios/{id}", new Pedido("A"), ct);
        using var b = await http.PostAsJsonAsync($"/envios/{id}", new Pedido("B"), ct);
        Assert.Equal(HttpStatusCode.OK, a.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, b.StatusCode);
    }

    [Fact]
    public async Task RecusaChaveDiferente()
    {
        using var host = new WebApplicationFactory<Program>();
        using var http = host.CreateClient();
        http.DefaultRequestHeaders.Add("Idempotency-Key", Guid.NewGuid().ToString());
        using var r = await http.PostAsJsonAsync($"/envios/{Guid.NewGuid()}", new Pedido("Oi"),
            TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
    }
}
