using Aplicacao;
using Dados;
using Execucao;
using Microsoft.Data.Sqlite;
using Orcamentos;
using Xunit;

public class ConcorrenciaTests
{
    [Fact]
    public async Task DuasConfirmacoesFinaisUmaUnicaGravacao()
    {
        using var lab = new Laboratorio();
        var balcao = lab.Balcao();
        var id = balcao.Abrir(new Escopo("Correia", 18000)).Id;
        balcao.Aceitar(id, 1);
        var msg = new Parecer(id.ToString(), 1, "AUT");
        var leitura = new Arquivo(lab.Banco).Obter(id);

        bool Tentar()
        {
            var caso = Atendimento.Retomar(leitura.Foto);
            var fato = caso.Receber(msg);
            try
            {
                new Arquivo(lab.Banco).Salvar(leitura, caso.Fotografar(), fato);
                return true;
            }
            catch (ConflitoDeGravacao) { return false; }
        }

        var ct = TestContext.Current.CancellationToken;
        var respostas = await Task.WhenAll(Task.Run(Tentar, ct), Task.Run(Tentar, ct));
        Assert.NotEqual(respostas[0], respostas[1]);
        Assert.True(balcao.Receber(id, msg).Liberada);
        Assert.Equal(1, Assert.Single(lab.VersoesLiberadas(id)));
    }

    [Fact]
    public void FichaAntigaNaoRessuscitaAceite()
    {
        using var lab = new Laboratorio();
        var balcao = lab.Balcao();
        var id = balcao.Abrir(new Escopo("Correia", 18000)).Id;
        balcao.Aceitar(id, 1);
        var repo = new Arquivo(lab.Banco);
        var antiga = repo.Obter(id);
        var copia = Atendimento.Retomar(antiga.Foto);
        var fato = copia.Receber(new Parecer(id.ToString(), 1, "AUT"));

        balcao.Revisar(id, 1, new Escopo("Tensor", 18500));
        Assert.Throws<ConflitoDeGravacao>(() => repo.Salvar(antiga, copia.Fotografar(), fato));
        Assert.Equal(2, balcao.Consultar(id).Versao);
        Assert.Empty(lab.VersoesLiberadas(id));
    }

    [Fact]
    public void FalhaAoGravarFatoDesfazMudanca()
    {
        using var lab = new Laboratorio();
        var balcao = lab.Balcao();
        var id = balcao.Abrir(new Escopo("Correia", 18000)).Id;
        balcao.Aceitar(id, 1);
        using var db = lab.Banco.Abrir();
        using var comando = db.CreateCommand();
        comando.CommandText = """
            CREATE TRIGGER interromper BEFORE INSERT ON liberacoes
            BEGIN SELECT RAISE(ABORT, 'falha de ensaio'); END;
            """;
        comando.ExecuteNonQuery();
        var msg = new Parecer(id.ToString(), 1, "AUT");
        var erro = Assert.Throws<SqliteException>(() => balcao.Receber(id, msg));
        Assert.Contains("falha de ensaio", erro.Message);
        var salvo = new Arquivo(lab.Banco).Obter(id);
        Assert.True(salvo.Foto.Aceita);
        Assert.False(salvo.Foto.Coberta);
        Assert.Equal(1L, salvo.Controle);
        Assert.Empty(lab.VersoesLiberadas(id));

        comando.CommandText = "DROP TRIGGER interromper";
        comando.ExecuteNonQuery();
        Assert.True(balcao.Receber(id, msg).Liberada);
        Assert.Single(lab.VersoesLiberadas(id));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void RecusaFatoAusenteOuTrocado(bool ausente)
    {
        using var lab = new Laboratorio();
        var id = lab.Balcao().Abrir(new Escopo("Correia", 18000)).Id;
        var repo = new Arquivo(lab.Banco);
        lab.Balcao().Aceitar(id, 1);
        var antes = repo.Obter(id);
        var atual = antes.Foto with { Coberta = true };
        var fato = ausente ? null : new ReparoLiberado(id, 2);
        Assert.Throws<ArgumentException>(() => repo.Salvar(antes, atual, fato));
        Assert.Equal(antes, repo.Obter(id));
    }
}
