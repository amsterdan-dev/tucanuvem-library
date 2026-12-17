using Aplicacao;
using Execucao;
using Orcamentos;
using Xunit;

public class RevisaoTests
{
    private readonly Guid id = Guid.NewGuid();
    private Atendimento Abrir() => new(id, new Escopo("Correia", 18000));
    private Parecer Cobertura(int versao) => new(id.ToString(), versao, "AUT");

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void NaoMisturaVersoes(bool clientePrimeiro)
    {
        var caso = Abrir();
        if (clientePrimeiro) caso.Aceitar(1);
        else caso.Receber(Cobertura(1));

        caso.Revisar(1, new Escopo("Tensor", 18000));
        Assert.Equal(2, caso.Versao);
        Assert.False(caso.Aceita);
        Assert.False(caso.Coberta);
        Assert.Throws<VersaoDivergente>(() => caso.Aceitar(1));
        Assert.Throws<ReferenciaIncompativel>(() => caso.Receber(Cobertura(1)));
        Assert.Null(caso.Receber(Cobertura(2)));
        Assert.False(caso.Liberada);
        Assert.Equal(new ReparoLiberado(id, 2), caso.Aceitar(2));
        Assert.Null(caso.Aceitar(2));
        Assert.Null(caso.Receber(Cobertura(2)));
    }

    [Fact]
    public void NaoReabreTrabalhoJaLiberado()
    {
        var caso = Abrir();
        caso.Aceitar(1);
        caso.Receber(Cobertura(1));
        Assert.Throws<ReparoJaLiberado>(() => caso.Revisar(1, new Escopo("Bomba", 26000)));
        Assert.Equal(1, caso.Versao);
        Assert.True(caso.Liberada);
    }

    [Fact]
    public void SemMudancaConservaCobertura()
    {
        var caso = Abrir();
        caso.Receber(Cobertura(1));
        caso.Revisar(1, new Escopo(" Correia ", 18000));
        Assert.Equal(new ReparoLiberado(id, 1), caso.Aceitar(1));
    }

    [Fact]
    public void NaoPulaEdicoes()
    {
        var ordem = new Ordem(id);
        Assert.Throws<ReferenciaIncompativel>(() => ordem.Acompanhar(3));
        Assert.Equal(1, ordem.Versao);
    }
}
