using Xunit;

public class JanelaTests
{
    [Theory]
    [InlineData(200, true, 249, true)]
    [InlineData(200, true, 250, false)]
    [InlineData(200, false, 10, false)]
    [InlineData(503, true, 5, false)]
    [InlineData(0, false, 3000, false)]
    public void JulgaResposta(int status, bool correta, int ms, bool esperado) =>
        Assert.Equal(esperado, new Observacao(1, status, correta, ms).Boa);

    [Fact]
    public void MediaEscondeUmaLoja()
    {
        var fila = Enumerable.Repeat(new Observacao(1, 200, true, 20), 90)
            .Concat(Enumerable.Repeat(new Observacao(2, 200, true, 1200), 10))
            .Append(new Observacao(7, 400, false, 1));
        var geral = Resumo.Calcular(fila);
        Assert.Equal(new Resumo(100, 10, -9, 138, 1200), geral);
        Assert.Equal(0, Resumo.Calcular(fila.Where(x => x.Loja == 1)).Ruins);

        var distintos = Enumerable.Range(1, 21).Select(ms => new Observacao(1, 200, true, ms));
        Assert.Equal(20, Resumo.Calcular(distintos.Reverse()).P95);
        var falha = new Observacao(2, 503, false, 300);
        var boas = Enumerable.Repeat(new Observacao(1, 200, true, 20), 99);
        Assert.Equal(-1, Resumo.Calcular(boas.Take(98).Append(falha)).Saldo);
        Assert.Equal(0, Resumo.Calcular(boas.Append(falha)).Saldo);
    }

    [Fact]
    public void SemTrafegoNaoHaNota() =>
        Assert.Throws<InvalidOperationException>(() => Resumo.Calcular([]));
}
