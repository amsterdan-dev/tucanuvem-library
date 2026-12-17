using Npgsql;
using Xunit;

public class BancoTests
{
    [Fact]
    public async Task Reabrir()
    {
        var ct = TestContext.Current.CancellationToken;
        var id = Guid.NewGuid();
        var um = new Fato(1, Guid.NewGuid(), 3, null);
        var dois = new Fato(2, Guid.NewGuid(), 3, um.Operacao);
        await using (var fonte = Banco.Abrir("provas"))
        {
            var banco = new Banco(fonte);
            await banco.Adicionar(id, um, ct);
            await banco.Adicionar(id, dois, ct);
        }
        await using var outra = Banco.Abrir("provas");
        var fatos = await new Banco(outra).Listar(id, ct);
        Assert.Equal([um, dois], fatos);
    }

    [Fact]
    public async Task SemTruncate()
    {
        await using var fonte = Banco.Abrir("provas");
        await using var cmd = fonte.CreateCommand("SELECT has_table_privilege('eventos','TRUNCATE')");
        Assert.Equal(false, await cmd.ExecuteScalarAsync(TestContext.Current.CancellationToken));
    }

    [Theory]
    [InlineData("UPDATE eventos SET tipo = 'x' WHERE false")]
    [InlineData("DELETE FROM eventos WHERE false")]
    public async Task Permissoes(string sql)
    {
        var ct = TestContext.Current.CancellationToken;
        await using var fonte = Banco.Abrir("provas");
        await using var conexao = await fonte.OpenConnectionAsync(ct);
        await using var tx = await conexao.BeginTransactionAsync(ct);
        await using var cmd = new NpgsqlCommand(sql, conexao, tx);
        var erro = await Assert.ThrowsAsync<PostgresException>(() => cmd.ExecuteNonQueryAsync(ct));
        Assert.Equal("42501", erro.SqlState);
    }
}
