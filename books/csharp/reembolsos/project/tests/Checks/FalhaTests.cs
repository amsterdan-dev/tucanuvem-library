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
            Assert.Equal(new[] { "1 43 Registrado", "Falha de armazenamento. Confira as linhas já processadas." },
                texto.ToString().Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries));

            using var db = host.Banco.Abrir();
            using var cmd = db.CreateCommand();
            cmd.CommandText = "DROP TRIGGER bloquear";
            cmd.ExecuteNonQuery();
            cmd.CommandText = """
                CREATE TRIGGER silenciar BEFORE INSERT ON auditoria WHEN NEW.codigo=41
                BEGIN SELECT RAISE(IGNORE); END;
                """;
            cmd.ExecuteNonQuery();
            Assert.Equal(5, Entrada.Rodar(["lia", arquivo], () => dados, TextWriter.Null));
            Assert.False(dados.Obter(41)!.Reembolsada);
            cmd.CommandText = "DROP TRIGGER silenciar";
            cmd.ExecuteNonQuery();
            using var retomada = new StringWriter();
            Assert.Equal(3, Entrada.Rodar(["lia", arquivo], () => dados, retomada));
            Assert.Equal(new[] { "1 43 Repetido", "2 41 Registrado", "3 999 Inexistente" },
                retomada.ToString().Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries));
            Assert.True(dados.Obter(41)!.Reembolsada);
            cmd.CommandText = "SELECT count(*) FROM pagamentos";
            Assert.Equal(2L, cmd.ExecuteScalar());
        }
        finally { File.Delete(arquivo); }
    }

    [Fact]
    public async Task SemPagamentoNaoHaRepeticao()
    {
        using var host = new Cenario();
        using var http = host.Cliente();
        using var db = host.Banco.Abrir();
        using var cmd = db.CreateCommand();
        cmd.CommandText = """
            CREATE TRIGGER omitir BEFORE INSERT ON pagamentos WHEN NEW.codigo=41
            BEGIN SELECT RAISE(IGNORE); END;
            """;
        cmd.ExecuteNonQuery();

        var dados = new Registro(host.Banco);
        var ct = TestContext.Current.CancellationToken;
        using var falha = await http.PostAsync("/despesas/41/reembolsos", null, ct);
        Assert.Equal(HttpStatusCode.InternalServerError, falha.StatusCode);
        var arquivo = Path.GetTempFileName();
        try
        {
            File.WriteAllText(arquivo, """
                {"despesa":41}
                {"despesa":43}
                """);
            using var texto = new StringWriter();
            Assert.Equal(5, Entrada.Rodar(["lia", arquivo], () => dados, texto));
            Assert.DoesNotContain("Repetido", texto.ToString());
            Assert.DoesNotContain("43", texto.ToString());
            Assert.False(dados.Obter(41)!.Reembolsada);
            Assert.False(dados.Obter(43)!.Reembolsada);
            cmd.CommandText = "SELECT COUNT(*) FROM auditoria";
            Assert.Equal(0L, cmd.ExecuteScalar());

            cmd.CommandText = "DROP TRIGGER omitir";
            cmd.ExecuteNonQuery();
            Assert.Equal(0, Entrada.Rodar(["lia", arquivo], () => dados, TextWriter.Null));
            using var nova = await http.PostAsync("/despesas/41/reembolsos", null, ct);
            Assert.Equal(HttpStatusCode.Conflict, nova.StatusCode);
            cmd.CommandText = "SELECT COUNT(*) FROM auditoria WHERE canal='Arquivo'";
            Assert.Equal(2L, cmd.ExecuteScalar());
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

    [Fact]
    public async Task GanhadorAssociado()
    {
        using var host = new Cenario();
        var banco = host.Banco;
        using var rendezvous = new Barrier(2);
        var ct = TestContext.Current.CancellationToken;
        var r = await Task.WhenAll(CanalReal(Canal.Http), CanalReal(Canal.Arquivo));
        var vencedor = Assert.Single(r, x => x.s.Situacao == Situacao.Registrado);
        Assert.Single(r, x => x.s.Situacao == Situacao.Repetido);
        using var db = banco.Abrir();
        using var cmd = db.CreateCommand();
        cmd.CommandText = """
            SELECT p.codigo, p.centavos, a.canal
            FROM pagamentos p LEFT JOIN auditoria a ON a.codigo=p.codigo
            """;
        using var linhas = cmd.ExecuteReader();
        Assert.True(linhas.Read());
        Assert.Equal(41, linhas.GetInt32(0));
        Assert.Equal(4280, linhas.GetInt32(1));
        Assert.Equal(vencedor.canal.ToString(), linhas.GetString(2));
        Assert.False(linhas.Read());

        Task<(Canal canal, Resposta s)> CanalReal(Canal canal) => Task.Run(() =>
        {
            var registro = new DepoisDaLeitura(new Registro(banco), rendezvous);
            return (canal, new Solicitar(registro).Executar(41, "lia", canal));
        }, ct);
    }

    private sealed class DepoisDaLeitura(IRegistro interno, Barrier ambos) : IRegistro
    {
        public Dominio.Despesa? Obter(int codigo)
        {
            var item = interno.Obter(codigo);
            if (!ambos.SignalAndWait(TimeSpan.FromSeconds(10)))
                throw new TimeoutException("Faltou a outra leitura");
            return item;
        }

        public bool TentarGravar(Dominio.Lancamento item, string pessoa, Canal canal) =>
            interno.TentarGravar(item, pessoa, canal);
    }
}
