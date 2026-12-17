using Xunit;

public class RepeticaoTests
{
    private readonly Guid id = Guid.NewGuid();
    private readonly Pedido p = new(Guid.NewGuid(), 3, 0);

    [Fact]
    public async Task DepoisDeLiberar()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var fonte = Banco.Abrir("provas");
        var banco = new Banco(fonte);
        var loja = new Bilheteria(banco);
        var liberar = new Pedido(Guid.NewGuid(), 3, 1, p.Operacao);
        var r = await loja.Executar(id, p, ct);
        Assert.NotNull(r);
        var s = await loja.Executar(id, liberar, ct);
        Assert.NotNull(s);
        Assert.Equal(r, await loja.Executar(id, p, ct));
        Assert.Equal(s, await loja.Executar(id, liberar, ct));
        Assert.Equal(2, (await banco.Listar(id, ct)).Count);
        Assert.Contains(3, (await loja.Ver(id, ct)).Livres);
    }

    [Fact]
    public async Task CorpoAlterado()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var fonte = Banco.Abrir("provas");
        var loja = new Bilheteria(new Banco(fonte));
        await loja.Executar(id, p, ct);
        Assert.Null(await loja.Executar(id, p with { Lugar = 4 }, ct));
        Assert.Null(await loja.Executar(id, p with { Esperada = 1 }, ct));
        Assert.Null(await loja.Executar(id, p with { Cancelar = Guid.NewGuid() }, ct));
    }

    [Fact]
    public async Task Gemeos()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var fonte = Banco.Abrir("provas");
        var banco = new Banco(fonte);
        var loja = new Bilheteria(banco);
        var respostas = await Task.WhenAll(
            Enumerable.Range(1, 8).Select(_ => loja.Executar(id, p, ct)));
        Assert.All(respostas, r => Assert.Equal(new Recibo(p.Operacao, 1), r));
        Assert.Single(await banco.Listar(id, ct));
    }

    [Fact]
    public async Task RecusaNaoConsomeChave()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var fonte = Banco.Abrir("provas");
        var loja = new Bilheteria(new Banco(fonte));
        var depois = new Pedido(Guid.NewGuid(), 4, 1);
        Assert.Null(await loja.Executar(id, depois, ct));
        await loja.Executar(id, p, ct);
        Assert.NotNull(await loja.Executar(id, depois, ct));
    }
}
