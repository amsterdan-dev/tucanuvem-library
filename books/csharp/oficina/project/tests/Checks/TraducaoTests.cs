using Aplicacao;
using Execucao;
using Orcamentos;
using Xunit;

public class TraducaoTests
{
    private readonly Guid id = Guid.NewGuid();

    [Fact]
    public void PreservaOrigemERevisao()
    {
        Assert.Equal(new Confirmacao(id, 3, Origem.Cliente),
            Fronteira.Traduzir(new ClienteAceitou(id, 3)));
        Assert.Equal(new Confirmacao(id, 3, Origem.Garantia),
            Fronteira.Traduzir(new Parecer(id.ToString(), 3, "AUT"), id, 3));
    }

    [Theory]
    [InlineData("NEG")]
    [InlineData("PEN")]
    public void SemAutorizacaoNaoHaFatoPositivo(string codigo) =>
        Assert.Null(Fronteira.Traduzir(new Parecer(id.ToString(), 1, codigo), id, 1));

    [Theory]
    [InlineData("APROVADO")]
    [InlineData("aut")]
    [InlineData(null)]
    public void NaoAdivinhaCodigos(string? codigo) =>
        Assert.Throws<MensagemInvalida>(() =>
            Fronteira.Traduzir(new Parecer(id.ToString(), 1, codigo), id, 1));

    [Fact]
    public void DistingueErroDeFormatoDeConflito()
    {
        Assert.Throws<MensagemInvalida>(() =>
            Fronteira.Traduzir(new Parecer("x", 1, "AUT"), id, 1));
        Assert.Throws<ReferenciaIncompativel>(() =>
            Fronteira.Traduzir(new Parecer(id.ToString(), 1, "AUT"), id, 2));
        Assert.Throws<ReferenciaIncompativel>(() =>
            Fronteira.Traduzir(new Parecer(Guid.NewGuid().ToString(), 1, "AUT"), id, 1));
    }
}
