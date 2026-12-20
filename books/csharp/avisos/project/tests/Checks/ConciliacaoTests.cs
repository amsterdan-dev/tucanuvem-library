using Fluxo;
using Xunit;

public class ConciliacaoTests
{
    private sealed class Historico(string corpo) : HttpMessageHandler, IHttpClientFactory
    {
        public HttpClient CreateClient(string name) =>
            new(this, false) { BaseAddress = new Uri("http://local/") };

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage req, CancellationToken ct)
        {
            Assert.Equal(HttpMethod.Get, req.Method);
            var conteudo = new StringContent(corpo, System.Text.Encoding.UTF8, "application/json");
            return Task.FromResult(new HttpResponseMessage(System.Net.HttpStatusCode.OK) { Content = conteudo });
        }
    }

    [Theory]
    [InlineData("ausente", "revisar")]
    [InlineData("invalido", "revisar")]
    [InlineData("nulo", "revisar")]
    [InlineData("duplicado", "revisar")]
    [InlineData("explicito", "concluido")]
    public async Task LeituraExigeRespostaCompleta(string forma, string esperado)
    {
        using var lab = new Laboratorio();
        var a = lab.Novo(false);
        Assert.Equal("enviar", lab.Banco.Reservar(a));
        var corpo = forma switch
        {
            "invalido" => "{",
            "nulo" => "null",
            "duplicado" => System.Text.Json.JsonSerializer.Serialize(
                new { a.Texto, Tentativas = 1, Efeitos = 1 })[..^1]
                + ""","ComChave":true,"ComChave":false}""",
            "ausente" => System.Text.Json.JsonSerializer.Serialize(
                new { a.Texto, Tentativas = 1, Efeitos = 1 }),
            _ => System.Text.Json.JsonSerializer.Serialize(
                new { a.Texto, ComChave = false, Tentativas = 1, Efeitos = 1 })
        };
        using var fabrica = new Historico(corpo);
        var servico = new Conciliar(lab.Banco, new Transporte(fabrica));
        Assert.Equal(esperado, await servico.Executar(a.Id, TestContext.Current.CancellationToken));
        Assert.Equal(esperado == "revisar" ? "incerto" : "concluido",
            new Banco(lab.Caminho).Consultar(a.Id)!.Estado);
    }

    [Theory]
    [InlineData(0, "incerto")]
    [InlineData(1, "concluido")]
    [InlineData(2, "revisar")]
    public async Task ConsultaSemReenviar(int quantidade, string esperado)
    {
        var ct = TestContext.Current.CancellationToken;
        using var lab = new Laboratorio();
        using var remoto = new Parceiro();
        var a = lab.Novo(false);
        Assert.Equal("enviar", lab.Banco.Reservar(a));
        for (int i = 0; i < quantidade; i++) await remoto.Transporte.Enviar(a, ct);
        var servico = new Conciliar(lab.Banco, remoto.Transporte);
        Assert.Equal(esperado, await servico.Executar(a.Id, ct));
        Assert.Equal(esperado, await servico.Executar(a.Id, ct));
        var estado = lab.Banco.Consultar(a.Id)!.Estado;
        Assert.Equal(quantidade == 1 ? "concluido" : "incerto", estado);
        if (quantidade > 0)
            Assert.Equal(quantidade, (await remoto.Conferir(a.Id, ct)).Tentativas);
    }

    [Fact]
    public async Task DivergenciaExigeRevisao()
    {
        var ct = TestContext.Current.CancellationToken;
        using var lab = new Laboratorio();
        using var remoto = new Parceiro();
        var a = lab.Novo(false);
        lab.Banco.Reservar(a);
        await remoto.Transporte.Enviar(a with { Texto = "Diferente" }, ct);
        var servico = new Conciliar(lab.Banco, remoto.Transporte);
        Assert.Equal("revisar", await servico.Executar(a.Id, ct));
        Assert.Equal("incerto", lab.Banco.Consultar(a.Id)!.Estado);
    }
}
