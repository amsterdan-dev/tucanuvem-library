using Aplicacao.Solicitacoes;
using Infra;
using Microsoft.Data.Sqlite;
using Xunit;

public class AuditoriaTests
{
    [Fact]
    public void FalhaNoCarimboDesfazPagamento()
    {
        using var host = new Cenario();
        using var db = host.Banco.Abrir();
        using var cmd = db.CreateCommand();
        cmd.CommandText = """
            CREATE TRIGGER parar BEFORE INSERT ON auditoria
            BEGIN SELECT RAISE(ABORT, 'sem carimbo'); END;
            """;
        cmd.ExecuteNonQuery();

        var registro = new Registro(host.Banco);
        var caso = new Solicitar(registro);
        var erro = Assert.Throws<SqliteException>(() => caso.Executar(41, "lia"));
        Assert.Contains("sem carimbo", erro.Message);
        Assert.False(registro.Obter(41)!.Reembolsada);

        cmd.CommandText = "DROP TRIGGER parar";
        cmd.ExecuteNonQuery();
        Assert.Equal(Situacao.Registrado, caso.Executar(41, "lia").Situacao);
        cmd.CommandText = "SELECT operador FROM auditoria";
        Assert.Equal("lia", cmd.ExecuteScalar());
    }

    [Fact]
    public void NegativaNaoViraPagamento()
    {
        using var host = new Cenario();
        var caso = new Solicitar(new Registro(host.Banco));
        Assert.Equal(Situacao.Proibido, caso.Executar(42, "lia").Situacao);
        using var db = host.Banco.Abrir();
        using var cmd = db.CreateCommand();
        cmd.CommandText = "SELECT COUNT(*) FROM auditoria";
        Assert.Equal(0L, cmd.ExecuteScalar());
    }

    [Fact]
    public void TitularDiferente()
    {
        using var host = new Cenario();
        var banco = host.Banco;
        var caso = new Solicitar(new Registro(banco));
        Assert.Equal(Situacao.Registrado, caso.Executar(42, "rui", Canal.Arquivo).Situacao);
        using var db = banco.Abrir();
        using var cmd = db.CreateCommand();
        cmd.CommandText = "SELECT operador||':'||canal||':'||instante FROM auditoria WHERE codigo=42";
        var antes = Assert.IsType<string>(cmd.ExecuteScalar());
        Assert.StartsWith("rui:Arquivo:", antes);
        Assert.Equal(Situacao.Repetido, caso.Executar(42, "rui", Canal.Http).Situacao);
        Assert.Equal(antes, cmd.ExecuteScalar());
    }
}
