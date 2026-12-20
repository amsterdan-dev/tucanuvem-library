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

        var nova = new Pedido(Guid.NewGuid(), 3, 2);
        Assert.Equal(new Recibo(nova.Operacao, 3), await loja.Executar(id, nova, ct));
        var outro = new Bilheteria(new Banco(fonte));
        Assert.Equal(r, await outro.Executar(id, p, ct));
        Assert.Equal(s, await outro.Executar(id, liberar, ct));
        Assert.Null(await outro.Executar(id, liberar with { Cancelar = nova.Operacao }, ct));
        Assert.DoesNotContain(3, (await outro.Ver(id, ct)).Livres);
        var fatos = await banco.Listar(id, ct);
        Assert.Equal(3, fatos.Count);
        Assert.Equal(nova.Operacao, fatos.Last().Operacao);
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

        var outra = Guid.NewGuid();
        var outroLugar = p with { Lugar = 1 };
        var outraVia = await loja.Executar(outra, outroLugar, ct);
        Assert.Equal(new Recibo(p.Operacao, 1), outraVia);
        Assert.Equal(outraVia, await loja.Executar(outra, outroLugar, ct));
        Assert.Equal(new Recibo(p.Operacao, 1), await loja.Executar(id, p, ct));
        var primeiraSessao = await loja.Ver(id, ct);
        var segundaSessao = await loja.Ver(outra, ct);
        Assert.Equal([1, 2], primeiraSessao.Livres);
        Assert.Equal([2, 3, 4], segundaSessao.Livres);
    }
}
