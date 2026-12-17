using Execucao;
using Xunit;

public class LinguagemTests
{
    [Theory]
    [InlineData(false, false, false)]
    [InlineData(true, false, false)]
    [InlineData(false, true, false)]
    [InlineData(true, true, true)]
    public void ExigeAsDuasDecisoes(bool aceite, bool cobertura, bool podeIniciar)
    {
        var resultado = PoliticaDeLiberacao.Permite(
            clienteAceitou: aceite, garantiaAutorizou: cobertura);
        Assert.Equal(podeIniciar, resultado);
    }
}
