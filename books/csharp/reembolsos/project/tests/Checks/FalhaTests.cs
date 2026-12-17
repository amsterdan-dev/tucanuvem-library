using System.Net;
using Aplicacao.Solicitacoes;
using Infra;
using Lote;
using Xunit;

public class FalhaTests
{
    private static void Interromper(Cenario host)
    {
        using var db = host.Banco.Abrir();
        using var cmd = db.CreateCommand();
        cmd.CommandText = """
            CREATE TRIGGER bloquear BEFORE INSERT ON auditoria WHEN NEW.codigo=41
            BEGIN SELECT RAISE(ABORT, 'detalhe interno'); END;
            """;
        cmd.ExecuteNonQuery();
    }

    [Fact]
    public async Task HttpNaoVazaDetalhe()
    {
        using var host = new Cenario();
        using var http = host.Cliente();
        Interromper(host);
        var ct = TestContext.Current.CancellationToken;
        using var r = await http.PostAsync("/despesas/41/reembolsos", null, ct);
        Assert.Equal(HttpStatusCode.InternalServerError, r.StatusCode);
        Assert.Equal("application/problem+json", r.Content.Headers.ContentType?.MediaType);
        Assert.DoesNotContain("detalhe interno", await r.Content.ReadAsStringAsync(ct));
        Assert.False(new Registro(host.Banco).Obter(41)!.Reembolsada);
    }

    [Fact]
    public void MantemLinhaConcluidaAntesDaFalha()
    {
        using var host = new Cenario();
        Interromper(host);
        var arquivo = Path.GetTempFileName();
        try
        {
            File.WriteAllText(arquivo, """
                {"despesa":43}
                {"despesa":41}
                {"despesa":999}
                """);
            var dados = new Registro(host.Banco);
            using var texto = new StringWriter();
            Assert.Equal(5, Entrada.Rodar(["lia", arquivo], () => dados, texto));
            Assert.True(dados.Obter(43)!.Reembolsada);
            Assert.False(dados.Obter(41)!.Reembolsada);
            Assert.DoesNotContain("detalhe interno", texto.ToString());
            Assert.DoesNotContain("999", texto.ToString());
        }
        finally { File.Delete(arquivo); }
    }

    [Fact]
    public async Task DuasLeiturasUmaVencedora()
    {
        using var host = new Cenario();
        var banco = host.Banco;
        var a = new Registro(banco);
        var b = new Registro(banco);
        var x = a.Obter(41)!.Reembolsar()!;
        var y = b.Obter(41)!.Reembolsar()!;
        var ct = TestContext.Current.CancellationToken;
        var respostas = await Task.WhenAll(
            Task.Run(() => a.TentarGravar(x, "lia", Canal.Http), ct),
            Task.Run(() => b.TentarGravar(y, "lia", Canal.Arquivo), ct));
        Assert.NotEqual(respostas[0], respostas[1]);
        using var db = banco.Abrir();
        using var cmd = db.CreateCommand();
        cmd.CommandText = "SELECT canal FROM auditoria";
        Assert.Equal(respostas[0] ? "Http" : "Arquivo", cmd.ExecuteScalar());
    }
}
