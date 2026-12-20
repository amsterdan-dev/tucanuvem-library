using Orcamentos;
using Xunit;

public class EscopoTests
{
    [Fact]
    public void ComparaConteudo()
    {
        var combinado = new Escopo(" Trocar correia ", 18000);
        Assert.Equal(new Escopo("Trocar correia", 18000), combinado);
        Assert.NotEqual(new Escopo("Trocar tensor", 18000), combinado);
        Assert.NotEqual(new Escopo("Trocar correia", 18001), combinado);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(1000000)]
    public void IncluiLimites(int valor) =>
        Assert.Equal(valor, new Escopo("Ajuste", valor).Centavos);

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(1000001)]
    public void RecusaValorForaDoPiloto(int valor) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => new Escopo("Ajuste", valor));

    [Fact]
    public void ExigeDescricaoUtil()
    {
        Assert.Throws<ArgumentException>(() => new Escopo("  ", 500));
        Assert.Throws<ArgumentException>(() => new Escopo("Correia\0 e tensor", 500));
        var limite = new string('x', 120);
        Assert.Equal(limite, new Escopo(" " + limite + " ", 500).Servico);
        Assert.Throws<ArgumentOutOfRangeException>(() => new Escopo(new string('x', 121), 500));
    }
}
