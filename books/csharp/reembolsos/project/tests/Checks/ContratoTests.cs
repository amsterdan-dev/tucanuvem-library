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
