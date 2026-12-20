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

    [Theory]
    [InlineData(0, 0, "limit")]
    [InlineData(30_001, 0, "limit")]
    [InlineData(5000, -1, "hillsFee")]
    [InlineData(5000, int.MaxValue - 2149, "hillsFee")]
    public void RecusaCadastroAntesDaPesagem(int grams, int fee, string parameter) =>
        Assert.Throws<ArgumentOutOfRangeException>(parameter, () => new Contract(grams, fee));

    [Fact]
    public void AceitaUltimoCentavoRepresentavel()
    {
        var club = new Contract(5000, int.MaxValue - 2150);
        Assert.Equal(int.MaxValue, club.Quote(new Parcel(5000, Zone.Hills)));
    }

    [Fact]
    public void ErroDeCadastroNaoViraFreteGratis() =>
        Assert.Throws<ArgumentException>(() => Rates.For("clue"));
}
