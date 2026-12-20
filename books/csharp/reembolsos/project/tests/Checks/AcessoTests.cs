using System.Net;
using System.Net.Http.Json;
using Aplicacao.Solicitacoes;
using Dominio;
using Infra;
using Xunit;

public class AcessoTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("visitante")]
    public async Task SemIdentidadeConhecida(string? pessoa)
    {
        using var servidor = new Cenario();
        using var http = pessoa is null ? servidor.CreateClient() : servidor.Cliente(pessoa);
        using var r = await http.PostAsync("/despesas/41/reembolsos", null,
            TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Unauthorized, r.StatusCode);
    }

    [Theory]
    [InlineData(41, "lia", "rui", 4280)]
    [InlineData(42, "rui", "lia", 15500)]
    public async Task NaoRevelaSeOutraPessoaJaRecebeu(int codigo, string dona, string outra, int valor)
    {
        using var servidor = new Cenario();
        using var a = servidor.Cliente(dona);
        using var b = servidor.Cliente(outra);
        var rota = $"/despesas/{codigo}/reembolsos";
        var ct = TestContext.Current.CancellationToken;
        using var antes = await b.PostAsync(rota, null, ct);
        using var certo = await a.PostAsync(rota, null, ct);
        using var depois = await b.PostAsync(rota, null, ct);
        Assert.Equal(HttpStatusCode.Forbidden, antes.StatusCode);
        Assert.Equal(HttpStatusCode.OK, certo.StatusCode);
        Assert.Equal(new Lancamento(codigo, valor), await certo.Content.ReadFromJsonAsync<Lancamento>(ct));
        using var repetido = await a.PostAsync(rota, null, ct);
        Assert.Equal(HttpStatusCode.Conflict, repetido.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, depois.StatusCode);
    }

    [Fact]
    public void ProtegeMesmoSemHttp()
    {
        var dados = new Memoria();
        var tentativa = new Solicitar(dados).Executar(41, "rui");
        Assert.Equal(Situacao.Proibido, tentativa.Situacao);
        Assert.False(dados.Obter(41)!.Reembolsada);
    }
}
