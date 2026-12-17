using Xunit;

public class BancoTests
{
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(9)]
    public async Task Recorte(int loja)
    {
        var ct = TestContext.Current.CancellationToken;
        await using var fonte = Catalogo.Abrir("provas");
        var itens = await new Catalogo(fonte).Ler(loja, ct);
        if (loja == 9) Assert.Empty(itens);
        else Assert.Equal(await new Amostra().Ler(loja, ct), itens);
    }

    [Fact]
    public async Task VolumeConhecido()
    {
        await using var fonte = Catalogo.Abrir("provas");
        await using var cmd = fonte.CreateCommand("SELECT count(*) FROM produto");
        Assert.Equal(20000L, await cmd.ExecuteScalarAsync(TestContext.Current.CancellationToken));
    }
}
