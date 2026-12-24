using Xunit;

public class ConferenciaTests
{
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public async Task DetectaDano(int loja)
    {
        var itens = (await new Amostra().Ler(loja, TestContext.Current.CancellationToken))
            .Select(p => p with { Revisao = 1 }).ToArray();
        if (loja == 1)
        {
            Assert.False(Conferencia.Confere(loja, itens));
            itens[1] = itens[1] with { Revisao = 4 };
            itens[3] = itens[3] with { Revisao = 7 };
        }
        Assert.True(Conferencia.Confere(loja, itens));
        Assert.False(Conferencia.Confere(loja, itens.Reverse().ToArray()));
        Assert.False(Conferencia.Confere(loja, itens[..4]));
        var original = itens[2];
        itens[2] = original with { Codigo = 30 };
        Assert.False(Conferencia.Confere(loja, itens));
        itens[2] = original with { Revisao = 9 };
        Assert.False(Conferencia.Confere(loja, itens));
        itens[2] = original with { Centavos = 99999 };
        Assert.False(Conferencia.Confere(loja, itens));
    }

    [Fact]
    public void RejeitaVersaoAntiga()
    {
        var antigos = Enumerable.Range(1, 5).Select(i => new Item(i, 1000 + i)).ToArray();
        Assert.False(Conferencia.Confere(1, antigos));
    }
}
