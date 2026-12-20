using System.Net;
using System.Net.Http.Json;
using Aplicacao.Solicitacoes;
using Infra;
using Xunit;

public class ExtratoTests
{
    [Fact]
    public async Task FiltraEOrdenaPorTitular()
    {
        using var host = new Cenario();
        using var http = host.Cliente();
        var caso = new Solicitar(new Registro(host.Banco));
        caso.Executar(43, "lia", Canal.Arquivo);
        caso.Executar(42, "rui", Canal.Http);
        using var r = await http.PostAsync("/despesas/41/reembolsos", null,
            TestContext.Current.CancellationToken);
        r.EnsureSuccessStatusCode();
        var itens = await http.GetFromJsonAsync<LinhaExtrato[]>("/meus-reembolsos",
            TestContext.Current.CancellationToken);
        Assert.Equal(new[] { new LinhaExtrato(41, 4280, "Http"),
            new LinhaExtrato(43, 870, "Arquivo") }, itens);
        using var rui = host.Cliente("rui");
        var outros = await rui.GetFromJsonAsync<LinhaExtrato[]>("/meus-reembolsos",
            TestContext.Current.CancellationToken);
        Assert.Equal(new[] { new LinhaExtrato(42, 15500, "Http") }, outros);
    }

    [Fact]
    public async Task SemOperadorNaoHaConsulta()
    {
        using var host = new Cenario();
        using var http = host.CreateClient();
        using var r = await http.GetAsync("/meus-reembolsos", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Unauthorized, r.StatusCode);
    }

    [Fact]
    public void PagamentoAnteriorAAuditoriaContinuaVisivel()
    {
        using var host = new Cenario();
        var banco = host.Banco;
        using var db = banco.Abrir();
        using var cmd = db.CreateCommand();
        cmd.CommandText = "INSERT INTO pagamentos VALUES (41, 4200)";
        cmd.ExecuteNonQuery();
        var consulta = new Extrato(banco);
        Assert.Equal(new LinhaExtrato(41, 4200, null), Assert.Single(consulta.Listar("lia")));
        Assert.Empty(consulta.Listar("rui"));
    }
}
