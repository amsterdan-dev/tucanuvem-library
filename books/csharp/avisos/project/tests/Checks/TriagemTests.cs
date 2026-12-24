using System.Net;
using System.Text.Json;
using Fluxo;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

public class TriagemTests
{
    [Theory]
    [InlineData("invalido")]
    [InlineData("null")]
    [InlineData("{}")]
    [InlineData("{\"Versao\":2}")]
    [InlineData("""{"Versao":1,"Aviso":{"Id":"782102c3-f493-41eb-a047-37101f76b799","Texto":"Oi","ComChave":false,"ComChave":true}}""")]
    public async Task SeparaSemPerderCorpo(string corpo)
    {
        var ct = TestContext.Current.CancellationToken;
        using var lab = new Laboratorio();
        using var remoto = new Parceiro();
        await using var mq = await Corretor.Criar(ct);
        var fila = mq.Fila;
        await fila.Publicar(fila.Nome, corpo, ct);
        var consumidor = new Consumidor(lab.Banco, fila, remoto.Transporte);
        Assert.Equal("separado", await consumidor.Passo(ct));
        Assert.Equal("vazio", await consumidor.Passo(ct));
        var erro = await fila.Obter(fila.Erros, ct);
        Assert.Equal(corpo, erro!.Corpo);
        Assert.Null(lab.Banco.Consultar(Guid.Parse("782102c3-f493-41eb-a047-37101f76b799")));
        await fila.Confirmar(erro, ct);
    }

    [Fact]
    public void CampoNovoNaoMudaOContrato()
    {
        var a = new Aviso(Guid.NewGuid(), "Oi", true);
        var corpo = JsonSerializer.Serialize(new { Versao = 1, Aviso = a, Cor = "azul" });
        Assert.Equal(a, Contrato.Ler(corpo));
        Assert.Throws<JsonException>(() => Contrato.Ler(JsonSerializer.Serialize(new Evento(2, a))));
        var incompleto = new { Versao = 1, Aviso = new { a.Id, a.Texto } };
        Assert.Throws<JsonException>(() => Contrato.Ler(JsonSerializer.Serialize(incompleto)));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task RecusaMantemOCorpoNaFilaDeErros(bool chave)
    {
        var ct = TestContext.Current.CancellationToken;
        await using var mq = await Corretor.Criar(ct);
        var a = new Aviso(Guid.NewGuid(), "Consulta às nove", chave);
        var corpo = JsonSerializer.Serialize(new Evento(1, a));
        await mq.Fila.Publicar(mq.Fila.Erros, corpo, ct);
        var esperado = chave ? Guid.NewGuid() : a.Id;
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            new Triagem(mq.Fila).Reprocessar(esperado, ct));
        await mq.Reabrir(ct);
        Assert.Null(await mq.Fila.Obter(mq.Fila.Nome, ct));
        var preservada = await mq.Esperar(ct, mq.Fila.Erros);
        Assert.Equal(corpo, preservada.Corpo);
        await mq.Fila.Confirmar(preservada, ct);
    }

    private sealed class Falha : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage req, CancellationToken ct) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.ServiceUnavailable));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ReporSoQuandoSeguro(bool chave)
    {
        var ct = TestContext.Current.CancellationToken;
        using var lab = new Laboratorio();
        using var remoto = new Parceiro();
        await using var mq = await Corretor.Criar(ct);
        var fila = mq.Fila;
        var a = lab.Novo(chave);
        lab.Banco.Registrar(a);
        await new Publicador(lab.Banco, fila).Passo(ct);
        var rede = new ServiceCollection().AdicionarEnvio(new Uri("http://local/"));
        rede.AddHttpClient(chave ? "seguro" : "simples").ConfigurePrimaryHttpMessageHandler(() => new Falha());
        using var servicos = rede.BuildServiceProvider();
        var ruim = new Consumidor(lab.Banco, fila, servicos.GetRequiredService<Transporte>());
        Assert.Equal(chave ? "separado" : "incerto", await ruim.Passo(ct));

        var triagem = new Triagem(fila);
        Assert.Equal(chave ? "reposto" : "vazio", await triagem.Reprocessar(a.Id, ct));
        var volta = new Consumidor(lab.Banco, fila, remoto.Transporte);
        Assert.Equal(chave ? "enviado" : "vazio", await volta.Passo(ct));
        if (chave) Assert.Equal(1, (await remoto.Conferir(a.Id, ct)).Efeitos);

        await mq.Reabrir(ct);
        Assert.Null(await mq.Fila.Obter(mq.Fila.Nome, ct));
        Assert.Null(await mq.Fila.Obter(mq.Fila.Erros, ct));
    }
}
