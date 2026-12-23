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
        cmd.CommandText = """
            CREATE TRIGGER ignorar BEFORE INSERT ON auditoria
            BEGIN SELECT RAISE(IGNORE); END;
            """;
        cmd.ExecuteNonQuery();
        Assert.Throws<CarimboAusenteException>(() => caso.Executar(41, "lia"));
        Assert.False(registro.Obter(41)!.Reembolsada);
        cmd.CommandText = "SELECT COUNT(*) FROM auditoria";
        Assert.Equal(0L, cmd.ExecuteScalar());
        cmd.CommandText = "DROP TRIGGER ignorar";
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
        Assert.False(new Registro(host.Banco).Obter(42)!.Reembolsada);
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
        using var db = banco.Abrir();
        using var cmd = db.CreateCommand();
        DateTime Agora()
        {
            cmd.CommandText = "SELECT CURRENT_TIMESTAMP";
            return Ler(Assert.IsType<string>(cmd.ExecuteScalar()));
        }
        static DateTime Ler(string texto) => DateTime.ParseExact(texto, "yyyy-MM-dd HH:mm:ss",
            System.Globalization.CultureInfo.InvariantCulture,
            System.Globalization.DateTimeStyles.AssumeUniversal |
            System.Globalization.DateTimeStyles.AdjustToUniversal);

        var inicio = Agora();
        Assert.Equal(Situacao.Registrado, caso.Executar(42, "rui", Canal.Arquivo).Situacao);
        var fim = Agora();
        cmd.CommandText = "SELECT operador||':'||canal||':'||instante FROM auditoria WHERE codigo=42";
        var antes = Assert.IsType<string>(cmd.ExecuteScalar());
        const string prefixo = "rui:Arquivo:";
        Assert.StartsWith(prefixo, antes);
        Assert.InRange(Ler(antes[prefixo.Length..]), inicio, fim);
        Assert.Equal(Situacao.Repetido, caso.Executar(42, "rui", Canal.Http).Situacao);
        Assert.Equal(antes, cmd.ExecuteScalar());

        // Simule uma gravação antiga sem esperar o relógio mudar.
        string leitura = cmd.CommandText;
        cmd.CommandText = "UPDATE auditoria SET instante='2001-01-01 00:00:00' WHERE codigo=42";
        Assert.Equal(1, cmd.ExecuteNonQuery());
        Assert.Equal(Situacao.Repetido, caso.Executar(42, "rui", Canal.Http).Situacao);
        cmd.CommandText = leitura;
        Assert.Equal(prefixo + "2001-01-01 00:00:00", cmd.ExecuteScalar());
    }
}
