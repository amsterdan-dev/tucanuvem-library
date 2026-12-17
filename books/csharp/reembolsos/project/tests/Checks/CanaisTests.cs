using Aplicacao.Solicitacoes;
using System.Net;
using Infra;
using Lote;
using Xunit;

public class CanaisTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task UmaVezNosDoisSentidos(bool lotePrimeiro)
    {
        using var host = new Cenario();
        using var http = host.Cliente();
        var caminho = Path.GetTempFileName();
        try
        {
            File.WriteAllText(caminho, """{"despesa":41}""");
            int Enviar() => Entrada.Rodar(["lia", caminho],
                () => new Registro(host.Banco), TextWriter.Null);

            if (lotePrimeiro) Assert.Equal(0, Enviar());
            using var r = await http.PostAsync("/despesas/41/reembolsos", null,
                TestContext.Current.CancellationToken);
            Assert.Equal(lotePrimeiro ? HttpStatusCode.Conflict : HttpStatusCode.OK, r.StatusCode);
            Assert.Equal(3, Enviar());
            using var db = host.Banco.Abrir();
            using var cmd = db.CreateCommand();
            cmd.CommandText = "SELECT SUM(centavos) FROM pagamentos";
            Assert.Equal(4280L, cmd.ExecuteScalar());
            cmd.CommandText = "SELECT canal FROM auditoria WHERE codigo = 41";
            Assert.Equal(lotePrimeiro ? "Arquivo" : "Http", cmd.ExecuteScalar());
        }
        finally { File.Delete(caminho); }
    }

    [Fact]
    public void LeituraAntigaNaoDuplica()
    {
        using var host = new Cenario();
        var a = new Registro(host.Banco);
        var b = new Registro(host.Banco);
        var x = a.Obter(43)!.Reembolsar()!;
        var y = b.Obter(43)!.Reembolsar()!;
        Assert.True(a.TentarGravar(x, "lia", Canal.Interno));
        Assert.False(b.TentarGravar(y, "lia", Canal.Interno));
        Assert.True(new Registro(host.Banco).Obter(43)!.Reembolsada);
    }
}
