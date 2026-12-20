using System.Text.Json;
using Fluxo;
using Microsoft.Data.Sqlite;
using Xunit;

public class SaidaTests
{
    [Fact]
    public void SobreviveAOutraConexao()
    {
        using var lab = new Laboratorio();
        var a = lab.Novo();
        Assert.True(lab.Banco.Registrar(a));
        var outro = new Banco(lab.Caminho).Preparar();
        var item = outro.Proximo()!;
        Assert.Equal(a.Id, item.Id);
        Assert.Equal(new Evento(1, a), JsonSerializer.Deserialize<Evento>(item.Corpo));
        outro.Marcar(a.Id);
        Assert.Null(lab.Banco.Proximo());
    }

    [Fact]
    public void NaoReabrePublicado()
    {
        using var lab = new Laboratorio();
        var a = lab.Novo();
        lab.Banco.Registrar(a);
        lab.Banco.Marcar(a.Id);
        Assert.False(lab.Banco.Registrar(a));
        Assert.Null(lab.Banco.Proximo());
        Assert.Throws<InvalidOperationException>(() => lab.Banco.Registrar(a with { Texto = "Outro" }));
    }

    [Fact]
    public void SaidaIgnoradaPermiteRetomarOMesmoPedido()
    {
        using var lab = new Laboratorio();
        var a = lab.Novo();
        using var db = lab.Banco.Abrir();
        using var cmd = db.CreateCommand();
        cmd.CommandText = """
            CREATE TRIGGER ignorar BEFORE INSERT ON saida
            BEGIN SELECT RAISE(IGNORE); END;
            """;
        cmd.ExecuteNonQuery();
        var erro = Assert.Throws<InvalidOperationException>(() => lab.Banco.Registrar(a));
        Assert.Equal("Saída ausente.", erro.Message);
        cmd.CommandText = "SELECT count(*) FROM pedidos";
        Assert.Equal(0L, cmd.ExecuteScalar());
        Assert.Null(lab.Banco.Proximo());

        cmd.CommandText = "DROP TRIGGER ignorar";
        cmd.ExecuteNonQuery();
        Assert.True(lab.Banco.Registrar(a));
        Assert.False(lab.Banco.Registrar(a));
        Assert.Equal(a.Id, lab.Banco.Proximo()!.Id);
    }

    [Fact]
    public void FalhaNaSaidaDesfazPedido()
    {
        using var lab = new Laboratorio();
        using var db = lab.Banco.Abrir();
        using var cmd = db.CreateCommand();
        cmd.CommandText = """
            CREATE TRIGGER parar BEFORE INSERT ON saida
            BEGIN SELECT RAISE(ABORT,'sem espaço'); END;
            """;
        cmd.ExecuteNonQuery();
        Assert.Throws<SqliteException>(() => lab.Banco.Registrar(lab.Novo()));
        cmd.CommandText = "SELECT count(*) FROM pedidos";
        Assert.Equal(0L, cmd.ExecuteScalar());
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void RecusaTextoVazio(string texto)
    {
        using var lab = new Laboratorio();
        Assert.Throws<ArgumentException>(() => lab.Banco.Registrar(lab.Novo() with { Texto = texto }));
    }
}
