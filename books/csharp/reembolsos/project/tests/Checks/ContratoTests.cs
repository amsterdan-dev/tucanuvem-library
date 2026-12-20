using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

public class ContratoTests
{
    [Fact]
    public async Task IdentificaServidor()
    {
        using var host = new Cenario();
        using var http = host.CreateClient();
        var dados = await http.GetFromJsonAsync<JsonElement>("/pronto",
            TestContext.Current.CancellationToken);
        Assert.Equal("reembolsos", dados.GetProperty("servico").GetString());
    }

    [Fact]
    public async Task LeiturasPessoaisRecusamArmazenamento()
    {
        using var host = new Cenario();
        using var lia = host.Cliente();
        using var rui = host.Cliente("rui");
        var ct = TestContext.Current.CancellationToken;
        using var pedido = await lia.PostAsync("/despesas/41/reembolsos", null, ct);
        pedido.EnsureSuccessStatusCode();
        const string rota = "/meus-reembolsos/41/comprovante";
        using var extrato = await lia.GetAsync("/meus-reembolsos", ct);
        using var via = await lia.GetAsync(rota, ct);
        using var alheia = await rui.GetAsync(rota, ct);
        Assert.Equal(System.Net.HttpStatusCode.OK, extrato.StatusCode);
        Assert.Equal(System.Net.HttpStatusCode.OK, via.StatusCode);
        Assert.Equal(System.Net.HttpStatusCode.NotFound, alheia.StatusCode);
        foreach (var r in new[] { extrato, via, alheia })
            Assert.True(r.Headers.CacheControl?.NoStore is true);
    }

    [Fact]
    public async Task CorpoNaoAlteraValor()
    {
        using var host = new Cenario();
        using var http = host.Cliente();
        var ct = TestContext.Current.CancellationToken;
        using var r = await http.PostAsJsonAsync("/despesas/41/reembolsos",
            new { centavos = 1, operador = "rui" }, ct);
        r.EnsureSuccessStatusCode();
        var dados = await r.Content.ReadFromJsonAsync<JsonElement>(ct);
        Assert.Equal(4280, dados.GetProperty("centavos").GetInt32());
    }
}
