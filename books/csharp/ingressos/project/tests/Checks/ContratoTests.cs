using System.Net;
using System.Net.Http.Json;
using Xunit;

public class ContratoTests
{
    [Fact]
    public async Task CancelamentoComCampoDoEvento()
    {
        await using var app = new Ensaio();
        using var http = app.CreateClient();
        await using var fonte = Banco.Abrir("provas");
        var banco = new Banco(fonte);
        var ct = TestContext.Current.CancellationToken;
        var sessao = Guid.NewGuid();
        var op = Guid.NewGuid();
        var alvo = Guid.NewGuid();
        var rota = $"/sessoes/{sessao}/comandos";
        var engano = new { operacao = op, lugar = 3, esperada = 0, cancelada = alvo };
        using var duvida = await http.PostAsJsonAsync(rota, engano, ct);
        Assert.Equal(HttpStatusCode.BadRequest, duvida.StatusCode);
        Assert.Empty(await banco.Listar(sessao, ct));

        using var correto = await http.PostAsJsonAsync(rota, new Pedido(op, 3, 0, alvo), ct);
        Assert.Equal(HttpStatusCode.Conflict, correto.StatusCode);
        Assert.Empty(await banco.Listar(sessao, ct));
    }

    [Fact]
    public async Task LugarDuplicadoNaoReserva()
    {
        await using var app = new Ensaio();
        using var http = app.CreateClient();
        await using var fonte = Banco.Abrir("provas");
        var banco = new Banco(fonte);
        var ct = TestContext.Current.CancellationToken;
        var sessao = Guid.NewGuid();
        var op = Guid.NewGuid();
        var rota = $"/sessoes/{sessao}/comandos";
        var json = $$"""{"operacao":"{{op}}","esperada":0,"lugar":2,"lugar":3}""";
        using var corpo = new StringContent(json, System.Text.Encoding.UTF8, "application/json");
        using var duvida = await http.PostAsync(rota, corpo, ct);
        Assert.Equal(HttpStatusCode.BadRequest, duvida.StatusCode);
        Assert.Empty(await banco.Listar(sessao, ct));

        var pedido = new Pedido(op, 2, 0);
        using var certo = await http.PostAsJsonAsync(rota, pedido, ct);
        Assert.Equal(HttpStatusCode.OK, certo.StatusCode);
        Assert.Equal(new Recibo(op, 1), await certo.Content.ReadFromJsonAsync<Recibo>(ct));
        Assert.Equal(new Fato(1, op, 2, null), Assert.Single(await banco.Listar(sessao, ct)));
    }

    [Theory]
    [InlineData("""{"operacao":"625c3f6c-0a34-42d2-b568-96f8adb35e22","lugar":3}""")]
    [InlineData("""{"lugar":3,"esperada":0}""")]
    [InlineData("""{"operacao":"625c3f6c-0a34-42d2-b568-96f8adb35e22","esperada":0}""")]
    public async Task CamposObrigatorios(string json)
    {
        await using var app = new Ensaio();
        using var http = app.CreateClient();
        using var corpo = new StringContent(json, System.Text.Encoding.UTF8, "application/json");
        var r = await http.PostAsync($"/sessoes/{Guid.NewGuid()}/comandos",
            corpo, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
    }
}
