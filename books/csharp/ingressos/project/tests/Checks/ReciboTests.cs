using System.Net;
using System.Net.Http.Json;
using Xunit;

public class ReciboTests
{
    private readonly string url = $"/sessoes/{Guid.NewGuid()}";

    [Fact]
    public async Task Aguarda()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var app = new Ensaio();
        using var http = app.CreateClient();
        var primeiro = new Pedido(Guid.NewGuid(), 3, 0);
        var r = await http.PostAsJsonAsync(url + "/comandos", primeiro, ct);
        r.EnsureSuccessStatusCode();
        var recibo = await r.Content.ReadFromJsonAsync<Recibo>(ct);
        Assert.Equal(new Recibo(primeiro.Operacao, 1), recibo);
        using var repetida = await http.PostAsJsonAsync(url + "/comandos", primeiro, ct);
        Assert.Equal(HttpStatusCode.OK, repetida.StatusCode);
        Assert.Equal(recibo, await repetida.Content.ReadFromJsonAsync<Recibo>(ct));
        using var troca = await http.PostAsJsonAsync(url + "/comandos", primeiro with { Lugar = 4 }, ct);
        Assert.Equal(HttpStatusCode.Conflict, troca.StatusCode);
        var alvo = url + $"?minima={recibo!.Versao}";
        var resposta = await http.GetAsync(alvo, ct);
        Assert.Equal(HttpStatusCode.Conflict, resposta.StatusCode);
        Assert.Equal(new Atraso(0, 1), await resposta.Content.ReadFromJsonAsync<Atraso>(ct));
        Assert.True(resposta.Headers.CacheControl?.NoStore);
        Assert.Equal(0, (await http.GetFromJsonAsync<Mapa>(url, ct))!.Versao);
        var segundo = new Pedido(Guid.NewGuid(), 1, 1);
        (await http.PostAsJsonAsync(url + "/comandos", segundo, ct)).EnsureSuccessStatusCode();
        (await http.PostAsync(url + "/projetar", null, ct)).EnsureSuccessStatusCode();
        var mapa = await http.GetFromJsonAsync<Mapa>(alvo, ct);
        Assert.Equal(2, mapa!.Versao);
        Assert.Equal([2, 4], mapa.Livres);
        Assert.Equal(HttpStatusCode.OK, (await http.GetAsync(url + "?minima=2", ct)).StatusCode);
    }

    [Theory]
    [InlineData("-1")]
    [InlineData("x")]
    public async Task MinimaInvalida(string valor)
    {
        await using var app = new Ensaio();
        using var http = app.CreateClient();
        var r = await http.GetAsync(url + "?minima=" + valor, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
    }
}
