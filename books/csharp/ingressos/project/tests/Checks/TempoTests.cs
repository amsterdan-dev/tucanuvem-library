using System.Net;
using System.Net.Http.Json;
using Xunit;

public class TempoTests
{
    private readonly Guid id = Guid.NewGuid();

    [Fact]
    public async Task MesmoMapaOutraSessaoDeVendas()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var app = new Ensaio();
        using var http = app.CreateClient();
        var url = $"/sessoes/{id}";
        var a = Guid.NewGuid();
        var b = Guid.NewGuid();
        Pedido[] pedidos = [new(a, 2, 0), new(b, 3, 1),
            new(Guid.NewGuid(), 2, 2, a), new(Guid.NewGuid(), 3, 3, b)];
        foreach (var p in pedidos)
            (await http.PostAsJsonAsync(url + "/comandos", p, ct)).EnsureSuccessStatusCode();

        var meio = await http.GetFromJsonAsync<Balanco>(url + "/versoes/2", ct);
        Assert.Equal([1, 4], meio!.Mapa.Livres);
        Assert.Equal(0, meio.Cancelamentos);
        var fim = await http.GetFromJsonAsync<Balanco>(url + "/versoes/4", ct);
        Assert.Equal([1, 2, 3, 4], fim!.Mapa.Livres);
        Assert.Equal((2, 2, 2), (fim.Reservas, fim.Cancelamentos, fim.Pico));
        Assert.Equal(4, fim.Mapa.Versao);

        var outra = $"/sessoes/{Guid.NewGuid()}";
        Pedido[] alternados = [new(a, 2, 0), new(Guid.NewGuid(), 2, 1, a),
            new(b, 3, 2), new(Guid.NewGuid(), 3, 3, b)];
        foreach (var p in alternados)
            (await http.PostAsJsonAsync(outra + "/comandos", p, ct)).EnsureSuccessStatusCode();

        var alternado = await http.GetFromJsonAsync<Balanco>(outra + "/versoes/4", ct);
        Assert.Equal(fim.Mapa.Versao, alternado!.Mapa.Versao);
        Assert.Equal(fim.Mapa.Livres, alternado.Mapa.Livres);
        Assert.Equal((2, 2, 1), (alternado.Reservas, alternado.Cancelamentos, alternado.Pico));

        Assert.Equal(0, (await http.GetFromJsonAsync<Mapa>(url, ct))!.Versao);
    }

    [Theory]
    [InlineData(-1, HttpStatusCode.BadRequest)]
    [InlineData(0, HttpStatusCode.OK)]
    [InlineData(1, HttpStatusCode.NotFound)]
    public async Task Limites(int numero, HttpStatusCode esperado)
    {
        await using var app = new Ensaio();
        using var http = app.CreateClient();
        var r = await http.GetAsync($"/sessoes/{id}/versoes/{numero}", TestContext.Current.CancellationToken);
        Assert.Equal(esperado, r.StatusCode);
    }
}
