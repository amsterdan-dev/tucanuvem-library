global using Xunit;

public class Contas
{
    [Theory]
    [InlineData("resma", 2, 6000)]
    [InlineData("caixa", 20, 60000)]
    public void CobraUmaVez(string unidade, int pecas, int total)
    {
        var linha = new Entrada(2, unidade, 75).Calcular()!;
        Assert.Equal(pecas, linha.Pecas);
        Assert.Equal(total, linha.Total);
    }

    [Fact]
    public void SemUnidade() => Assert.Null(new Entrada(2, null, 75).Calcular());
}
