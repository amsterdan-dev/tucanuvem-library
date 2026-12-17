using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

public class BalcaoTests
{
    [Fact]
    public async Task UsaValorDaDespesa()
    {
        using var servidor = new Cenario();
        using var http = servidor.Cliente();
        var ct = TestContext.Current.CancellationToken;
        using var r = await http.PostAsync("/despesas/41/reembolsos", null, ct);
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var dados = await r.Content.ReadFromJsonAsync<JsonElement>(ct);
        Assert.Equal(41, dados.GetProperty("codigo").GetInt32());
        Assert.Equal(4280, dados.GetProperty("centavos").GetInt32());
    }

    [Fact]
    public async Task SegundoCliqueEncontraConflito()
    {
        using var servidor = new Cenario();
        using var http = servidor.Cliente();
        var ct = TestContext.Current.CancellationToken;
        const string rota = "/despesas/41/reembolsos";
        using var primeiro = await http.PostAsync(rota, null, ct);
        using var segundo = await http.PostAsync(rota, null, ct);
        Assert.Equal(HttpStatusCode.OK, primeiro.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, segundo.StatusCode);
    }

    [Theory]
    [InlineData("999")]
    [InlineData("taxi")]
    public async Task CaminhoSemDespesa(string chave)
    {
        using var servidor = new Cenario();
        using var http = servidor.Cliente();
        var ct = TestContext.Current.CancellationToken;
        using var r = await http.PostAsync($"/despesas/{chave}/reembolsos", null, ct);
        Assert.Equal(HttpStatusCode.NotFound, r.StatusCode);
    }
}
