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
        private readonly string arquivo = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}.db");

        protected override void ConfigureWebHost(IWebHostBuilder builder) =>
            builder.UseSetting("ArquivoOficina", arquivo);

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (disposing) File.Delete(arquivo);
        }
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task RevisaEConfirmaSemMisturar(bool clientePrimeiro)
    {
        using var host = new Host();
        using var http = host.CreateClient();
        var ct = TestContext.Current.CancellationToken;
        using var inicio = await http.PostAsJsonAsync("/atendimentos",
            new Pedido("Correia", 18000), ct);
        Assert.Equal(HttpStatusCode.Created, inicio.StatusCode);
        var caminho = inicio.Headers.Location!.ToString();
        var foto = await http.GetFromJsonAsync<JsonElement>(caminho, ct);
        var referencia = foto.GetProperty("id").GetString();

        async Task Enviar(string rota, object corpo, int esperado = 200)
        {
            using var resposta = await http.PostAsJsonAsync(caminho + rota, corpo, ct);
            Assert.Equal(esperado, (int)resposta.StatusCode);
        }

        async Task ConferirRevisao()
        {
            var ficha = await http.GetFromJsonAsync<JsonElement>(caminho, ct);
            Assert.Equal(referencia, ficha.GetProperty("id").GetString());
            Assert.Equal(2, ficha.GetProperty("versao").GetInt32());
            Assert.Equal("Tensor", ficha.GetProperty("servico").GetString());
            Assert.Equal(18500, ficha.GetProperty("centavos").GetInt32());
        }

        var antiga = new { referencia, edicao = 1, codigo = "AUT" };
        var nova = new { referencia, edicao = 2, codigo = "AUT" };
        await Enviar("/pareceres", antiga);
        await Enviar("/revisoes", new Revisao(1, "Tensor", 18500));
        await ConferirRevisao();
        await Enviar("/aceites", new { }, 400);
        await Enviar("/revisoes", new { servico = "Bomba", centavos = 40000 }, 400);
        foreach (var valor in new[] { 0, -1 })
        {
            await Enviar("/aceites", new Aceite(valor), 400);
            await Enviar("/revisoes", new Revisao(valor, "Bomba", 40000), 400);
        }
        await Enviar("/revisoes", new Revisao(1, "Bomba", 40000), 409);
        await Enviar("/pareceres", antiga, 409);
        await Enviar("/aceites", new Aceite(1), 409);
        await Enviar("/pareceres", new { referencia, edicao = 2, codigo = "?" }, 400);
        await ConferirRevisao();
        var recusas = await http.GetFromJsonAsync<JsonElement>(caminho, ct);
        Assert.False(recusas.GetProperty("aceita").GetBoolean());
        Assert.False(recusas.GetProperty("coberta").GetBoolean());
        if (clientePrimeiro) await Enviar("/aceites", new Aceite(2));
        else await Enviar("/pareceres", nova);
        var duplicado = $$"""{"referencia":"{{referencia}}","edicao":1,"edicao":2,"codigo":"AUT"}""";
        using var corpo = new StringContent(duplicado, System.Text.Encoding.UTF8, "application/json");
        using var ambigua = await http.PostAsync(caminho + "/pareceres", corpo, ct);
        Assert.Equal(HttpStatusCode.BadRequest, ambigua.StatusCode);
        await Enviar("/revisoes", new { versao = 2, centavos = 18500 }, 400);
        await Enviar("/revisoes", new { versao = 2, servico = (string?)null, centavos = 18500 }, 400);
        await Enviar("/revisoes", new Revisao(2, "Correia\0 e tensor", 18500), 400);
        await ConferirRevisao();
        var meio = await http.GetFromJsonAsync<JsonElement>(caminho, ct);
        Assert.Equal(clientePrimeiro, meio.GetProperty("aceita").GetBoolean());
        Assert.Equal(!clientePrimeiro, meio.GetProperty("coberta").GetBoolean());
        Assert.False(meio.GetProperty("liberada").GetBoolean());

        await Enviar("/aceites", new Aceite(2));
        await Enviar("/pareceres", nova);
        await Enviar("/aceites", new Aceite(2));
        await Enviar("/revisoes", new Revisao(2, "Filtro", 4200), 409);
        await ConferirRevisao();
        var fim = await http.GetFromJsonAsync<JsonElement>(caminho, ct);
        Assert.True(fim.GetProperty("liberada").GetBoolean());
        Assert.Equal(2, fim.GetProperty("versao").GetInt32());
        var painel = await http.GetFromJsonAsync<JsonElement>("/painel", ct);
        Assert.Equal(0, painel.GetArrayLength());
        using var atualizar = await http.PostAsync("/painel/atualizacoes", null, ct);
        atualizar.EnsureSuccessStatusCode();
        var lista = await http.GetFromJsonAsync<JsonElement>("/painel", ct);
        Assert.Equal(1, lista.GetArrayLength());
        Assert.Equal(2, lista[0].GetProperty("versao").GetInt32());
    }

    [Fact]
    public async Task DistingueEntradaInvalidaDeAusencia()
    {
        using var host = new Host();
        using var http = host.CreateClient();
        var ct = TestContext.Current.CancellationToken;
        using var invalido = await http.PostAsJsonAsync("/atendimentos", new Pedido("", 500), ct);
        using var semValor = await http.PostAsJsonAsync("/atendimentos", new Pedido("Tensor", 0), ct);
        Assert.Equal(HttpStatusCode.BadRequest, semValor.StatusCode);
        using var ausente = await http.GetAsync($"/atendimentos/{Guid.NewGuid()}", ct);
        Assert.Equal(HttpStatusCode.BadRequest, invalido.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, ausente.StatusCode);
    }
}
