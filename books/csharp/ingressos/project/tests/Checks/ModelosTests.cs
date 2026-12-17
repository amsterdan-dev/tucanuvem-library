using Xunit;

public class ModelosTests
{
    [Fact]
    public async Task MapaIndependente()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var fonte = Banco.Abrir("provas");
        var loja = new Bilheteria(new Banco(fonte));
        var id = Guid.NewGuid();
        var antes = (await loja.Ver(id, ct));
        Assert.NotNull(await loja.Executar(id, new(Guid.NewGuid(), 3, 0), ct));
        Assert.Contains(3, antes.Livres);
        Assert.DoesNotContain(3, (await loja.Ver(id, ct)).Livres);
        Assert.Contains(3, (await loja.Ver(Guid.NewGuid(), ct)).Livres);
    }

    [Fact]
    public async Task OutraPoltrona()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var fonte = Banco.Abrir("provas");
        var loja = new Bilheteria(new Banco(fonte));
        var id = Guid.NewGuid();
        await loja.Executar(id, new(Guid.NewGuid(), 3, 0), ct);
        Assert.Null(await loja.Executar(id, new(Guid.NewGuid(), 2, 0), ct));
        Assert.Equal(1, (await loja.Ver(id, ct)).Versao);
    }

    [Fact]
    public async Task OperacaoUnica()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var fonte = Banco.Abrir("provas");
        var loja = new Bilheteria(new Banco(fonte));
        var id = Guid.NewGuid();
        var op = Guid.NewGuid();
        await loja.Executar(id, new(op, 3, 0), ct);
        Assert.Null(await loja.Executar(id, new(op, 2, 1), ct));
    }
}
