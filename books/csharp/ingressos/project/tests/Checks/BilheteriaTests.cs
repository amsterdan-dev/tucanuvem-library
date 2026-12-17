using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Hosting;
using Xunit;

public class Ensaio : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
        => builder.UseSetting("Dados", "provas");
}

public class BilheteriaTests
{
    [Fact]
    public async Task Estreia()
    {
        await using var app = new Ensaio();
        var ct = TestContext.Current.CancellationToken;
        using var http = app.CreateClient();
        string url = $"/sessoes/{Guid.NewGuid()}";
        var mapa = await http.GetFromJsonAsync<Mapa>(url, ct);
        Assert.Equal(0, mapa!.Versao);
        Assert.Equal([1, 2, 3, 4], mapa.Livres);

        var p = new Pedido(Guid.NewGuid(), 3, 0);
        var resposta = await http.PostAsJsonAsync(url + "/comandos", p, ct);
        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        Assert.Equal(new Recibo(p.Operacao, 1), await resposta.Content.ReadFromJsonAsync<Recibo>(ct));
        using var avancou = await http.PostAsync(url + "/projetar", null, ct);
        avancou.EnsureSuccessStatusCode();
        var depois = await http.GetFromJsonAsync<Mapa>(url, ct);
        Assert.Equal([1, 2, 4], depois!.Livres);
        var proximo = new Pedido(Guid.NewGuid(), 3, 1);
        Assert.Equal(HttpStatusCode.Conflict,
            (await http.PostAsJsonAsync(url + "/comandos", proximo, ct)).StatusCode);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(5, 0)]
    [InlineData(2, -1)]
    public async Task ForaDaSala(int lugar, int esperada)
    {
        await using var app = new Ensaio();
        var ct = TestContext.Current.CancellationToken;
        using var http = app.CreateClient();
        var resposta = await http.PostAsJsonAsync($"/sessoes/{Guid.NewGuid()}/comandos",
            new Pedido(Guid.NewGuid(), lugar, esperada), ct);
        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
    }
}
