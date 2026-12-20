using Freight;
using Xunit;

public class StrategyTests
{
    [Theory]
    [InlineData("loja", 1001, 1800)]
    [InlineData("clube", 1001, 1500)]
    [InlineData("clube", 5000, 2250)]
    [InlineData("clube", 5001, null)]
    public void UsaContratoSelecionado(string code, int grams, int? cents)
    {
        IRate rate = Rates.For(code);
        Assert.Equal(cents, rate.Quote(new Parcel(grams, Zone.Hills)));
    }

    [Fact]
    public void ClubeNaCidadeNaoCobraSerra()
    {
        var club = Rates.For("clube");
        Assert.Equal(1400, club.Quote(new Parcel(1001, Zone.City)));
    }

    [Fact]
    public void ErroDeCadastroNaoViraFreteGratis() =>
        Assert.Throws<ArgumentException>(() => Rates.For("clue"));
}
