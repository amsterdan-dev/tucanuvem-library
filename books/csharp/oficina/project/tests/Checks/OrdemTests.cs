using Execucao;
using Xunit;

public class OrdemTests
{
    private readonly Guid id = Guid.NewGuid();

    [Theory]
    [InlineData(Origem.Cliente, Origem.Garantia)]
    [InlineData(Origem.Garantia, Origem.Cliente)]
    public void LiberaUmaVezEmQualquerOrdem(Origem primeira, Origem segunda)
    {
        var ordem = new Ordem(id);
        var a = new Confirmacao(id, 1, primeira);
        var b = new Confirmacao(id, 1, segunda);
        Assert.Null(ordem.Registrar(a));
        Assert.Null(ordem.Registrar(a));
        Assert.False(ordem.Liberada);
        Assert.Equal(new ReparoLiberado(id, 1), ordem.Registrar(b));
        Assert.Null(ordem.Registrar(b));
        Assert.Null(ordem.Registrar(a));
        Assert.True(ordem.Liberada);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    public void RecusaOutraVersao(int versao)
    {
        var ordem = new Ordem(id);
        Assert.Throws<ReferenciaIncompativel>(() =>
            ordem.Registrar(new Confirmacao(id, versao, Origem.Garantia)));
        Assert.False(ordem.TemCobertura);
    }

    [Fact]
    public void RecusaOutraOrdemMesmoNaMesmaVersao()
    {
        var ordem = new Ordem(id);
        Assert.Throws<ReferenciaIncompativel>(() =>
            ordem.Registrar(new Confirmacao(Guid.NewGuid(), 1, Origem.Cliente)));
        Assert.False(ordem.TemAceite);
    }

    [Fact]
    public void OrigemInexistenteNaoValeComoGarantia()
    {
        var ordem = new Ordem(id);
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            ordem.Registrar(new Confirmacao(id, 1, (Origem)99)));
    }
}
