using Xunit;

public class DisputaTests
{
    [Theory]
    [InlineData(3)]
    [InlineData(4)]
    public async Task MesmaPosicao(int segundo)
    {
        var ct = TestContext.Current.CancellationToken;
        await using var a = Banco.Abrir("provas");
        await using var b = Banco.Abrir("provas");
        var x = new Banco(a);
        var y = new Banco(b);
        var id = Guid.NewGuid();
        var um = Escrita.Repor(await x.Listar(id, ct)).Decidir(new(Guid.NewGuid(), 3, 0));
        var dois = Escrita.Repor(await y.Listar(id, ct)).Decidir(new(Guid.NewGuid(), segundo, 0));
        Assert.NotNull(um);
        Assert.NotNull(dois);
        var gravados = await Task.WhenAll(x.Adicionar(id, um, ct), y.Adicionar(id, dois, ct));
        Assert.NotEqual(gravados[0], gravados[1]);
        var unico = Assert.Single(await y.Listar(id, ct));
        Assert.Equal(gravados[0] ? um : dois, unico);
    }

    [Fact]
    public async Task OperacaoEmDuasPosicoes()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var fonte = Banco.Abrir("provas");
        var banco = new Banco(fonte);
        var id = Guid.NewGuid();
        var f = new Fato(1, Guid.NewGuid(), 3, null);
        Assert.True(await banco.Adicionar(id, f, ct));
        Assert.False(await banco.Adicionar(id, f with { Versao = 2, Lugar = 4 }, ct));
    }

    [Fact]
    public async Task DozeGuiches()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var fonte = Banco.Abrir("provas");
        var loja = new Bilheteria(new Banco(fonte));
        var id = Guid.NewGuid();
        var tentativas = Enumerable.Range(1, 12)
            .Select(_ => loja.Executar(id, new(Guid.NewGuid(), 3, 0), ct));
        var respostas = await Task.WhenAll(tentativas);
        Assert.Single(respostas, r => r?.Versao == 1);
        Assert.Equal(11, respostas.Count(r => r is null));
    }
}
