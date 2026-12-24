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
        Assert.Equal(chave, h.ComChave);
        if (chave) http.DefaultRequestHeaders.Remove("Idempotency-Key");
        else http.DefaultRequestHeaders.Add("Idempotency-Key", id.ToString());
        using var troca = await http.PostAsJsonAsync($"/envios/{id}", new Pedido("Pronto"), ct);
        Assert.Equal(HttpStatusCode.Conflict, troca.StatusCode);
        Assert.Equal(h, await http.GetFromJsonAsync<Historico>($"/historico/{id}", ct));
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
        var h = await http.GetFromJsonAsync<Historico>($"/historico/{id}", ct);
        Assert.Equal(new Historico("A", true, 1, 1), h);
    }

    [Fact]
    public async Task RecusaTextoAmbiguoSemEfeito()
    {
        using var host = new WebApplicationFactory<Program>();
        using var http = host.CreateClient();
        var id = Guid.NewGuid();
        var ct = TestContext.Current.CancellationToken;
        using var corpo = new StringContent("""{"texto":"Sala 1","texto":"Sala 2"}""",
            System.Text.Encoding.UTF8, "application/json");
        using var envio = await http.PostAsync($"/envios/{id}", corpo, ct);
        Assert.Equal(HttpStatusCode.BadRequest, envio.StatusCode);
        using var consulta = await http.GetAsync($"/historico/{id}", ct);
        Assert.Equal(HttpStatusCode.NotFound, consulta.StatusCode);
    }

    [Fact]
    public async Task RecusaChaveDiferente()
    {
        using var host = new WebApplicationFactory<Program>();
        host.UseKestrel(0);
        using var http = host.CreateClient();
        var ct = TestContext.Current.CancellationToken;
        var id = Guid.NewGuid();
        string[][] invalidas = [[Guid.NewGuid().ToString()], [""], [id.ToString(), id.ToString()]];
        foreach (var cabecalho in invalidas)
        {
            http.DefaultRequestHeaders.Remove("Idempotency-Key");
            Assert.True(http.DefaultRequestHeaders.TryAddWithoutValidation("Idempotency-Key", cabecalho));
            using var r = await http.PostAsJsonAsync($"/envios/{id}", new Pedido("Oi"), ct);
            Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
        }
        using var consulta = await http.GetAsync($"/historico/{id}", ct);
        Assert.Equal(HttpStatusCode.NotFound, consulta.StatusCode);
    }
}
