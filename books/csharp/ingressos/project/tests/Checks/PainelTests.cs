using Xunit;

public class PainelTests
{
    [Fact]
    public async Task LeituraAtrasada()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var fonte = Banco.Abrir("provas");
        var banco = new Banco(fonte);
        var id = Guid.NewGuid();
        var painel = new Projetor(fonte, banco);
        var loja = new Bilheteria(banco);
        await loja.Executar(id, new(Guid.NewGuid(), 3, 0), ct);
        Assert.Equal(0, (await painel.Ler(id, ct)).Versao);
        Assert.Null(await loja.Executar(id, new(Guid.NewGuid(), 3, 1), ct));
        Assert.Equal(1, (await painel.Avancar(id, ct)).Versao);
        Assert.DoesNotContain(3, (await painel.Ler(id, ct)).Livres);
        Assert.Single(await banco.Listar(id, ct));
    }

    [Fact]
    public async Task AvancoRepetido()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var fonte = Banco.Abrir("provas");
        var banco = new Banco(fonte);
        var painel = new Projetor(fonte, banco);
        var id = Guid.NewGuid();
        var op = Guid.NewGuid();
        await banco.Adicionar(id, new(1, op, 3, null), ct);
        await banco.Adicionar(id, new(2, Guid.NewGuid(), 3, op), ct);
        await painel.Avancar(id, ct);
        var fim = await painel.Avancar(id, ct);
        Assert.Equal(2, fim.Versao);
        Assert.Equal([1, 2, 3, 4], fim.Livres);
    }
}
