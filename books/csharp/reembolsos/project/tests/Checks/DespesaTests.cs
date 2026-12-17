using Dominio;
using Xunit;

public class DespesaTests
{
    [Theory]
    [InlineData(41, 4280)]
    [InlineData(57, 1)]
    public void SoUmaVezPeloValorOriginal(int codigo, int valor)
    {
        var despesa = new Despesa(codigo, "lia", valor);
        Assert.Equal(new Lancamento(codigo, valor), despesa.Reembolsar());
        Assert.True(despesa.Reembolsada);
        Assert.Null(despesa.Reembolsar());
    }

    [Fact]
    public void LembraDoPagamentoAnterior() =>
        Assert.Null(new Despesa(41, "lia", 4280, true).Reembolsar());

    [Theory]
    [InlineData(0, "lia", 80)]
    [InlineData(1, " ", 80)]
    [InlineData(1, "lia", 0)]
    [InlineData(1, "lia", -1)]
    public void RecusaCadastroInvalido(int codigo, string pessoa, int valor) =>
        Assert.ThrowsAny<ArgumentException>(() => new Despesa(codigo, pessoa, valor));
}
