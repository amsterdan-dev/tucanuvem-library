using Orcamentos;
using Xunit;

public class PropostaTests
{
    private readonly Guid id = Guid.NewGuid();
    private readonly Escopo inicial = new("Correia", 18000);

    [Fact]
    public void AceiteRepetidoNaoProduzOutroFato()
    {
        var p = new Proposta(id, inicial);
        Assert.Equal(new ClienteAceitou(id, 1), p.Aceitar(1));
        Assert.Null(p.Aceitar(1));
        Assert.True(p.Aceita);
    }

    [Theory]
    [InlineData("Tensor", 18000)]
    [InlineData("Correia", 18500)]
    public void AlteracaoRealInvalidaAceite(string texto, int valor)
    {
        var p = new Proposta(id, inicial);
        p.Aceitar(1);
        Assert.Equal(new PropostaRevisada(id, 2), p.Revisar(1, new Escopo(texto, valor)));
        Assert.False(p.Aceita);
        Assert.Throws<VersaoDivergente>(() => p.Aceitar(1));
        Assert.Throws<VersaoDivergente>(() => p.Revisar(1, inicial));
        Assert.Equal(new ClienteAceitou(id, 2), p.Aceitar(2));
    }

    [Fact]
    public void EspacosNaoExigemNovaAssinatura()
    {
        var p = new Proposta(id, inicial);
        p.Aceitar(1);
        Assert.Null(p.Revisar(1, new Escopo(" Correia ", 18000)));
        Assert.True(p.Aceita);
        Assert.Equal(1, p.Versao);
    }

    [Fact]
    public void SemIdentidadeNaoHaProposta() =>
        Assert.Throws<ArgumentException>(() => new Proposta(Guid.Empty, inicial));
}
