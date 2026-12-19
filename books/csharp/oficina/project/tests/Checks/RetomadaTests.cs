using Aplicacao;
using Execucao;
using Orcamentos;
using Xunit;

public class RetomadaTests
{
    private readonly Guid id = Guid.NewGuid();

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void ReconstrucaoNaoRepeteLiberacao(bool aceita, bool coberta)
    {
        var estado = new Estado(id, 7, "Tensor", 18000, aceita, coberta);
        var caso = Atendimento.Retomar(estado);
        Assert.Equal(estado, caso.Fotografar());
        var primeiro = caso.Aceitar(7);
        Assert.Equal(estado with { Aceita = true }, caso.Fotografar());
        Assert.Equal(coberta, caso.Liberada);
        Assert.Equal(!aceita && coberta, primeiro is not null);

        // Bia fecha o programa antes de a garantia voltar a ligar.
        caso = Atendimento.Retomar(caso.Fotografar());
        var segundo = caso.Receber(new Parecer(id.ToString(), 7, "AUT"));
        Assert.True(caso.Liberada);
        Assert.Equal(!coberta, segundo is not null);
        var fatos = new[] { primeiro, segundo }.OfType<ReparoLiberado>().ToArray();
        if (aceita && coberta) Assert.Empty(fatos);
        else Assert.Equal(new ReparoLiberado(id, 7), Assert.Single(fatos));
    }

    [Fact]
    public void FotografiaNaoAcompanhaEdicoes()
    {
        var caso = new Atendimento(id, new Escopo("Correia", 18000));
        var foto = caso.Fotografar();
        caso.Revisar(1, new Escopo("Tensor", 18000));
        Assert.Equal("Correia", foto.Servico);
        Assert.Equal(1, foto.Versao);
        Assert.Equal(2, caso.Versao);
    }

    [Fact]
    public void RejeitaEdicaoCorrompida() =>
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            Atendimento.Retomar(new Estado(id, 0, "Tensor", 18000, false, false)));
}
