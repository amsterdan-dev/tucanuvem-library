using Aplicacao.Solicitacoes;
using Importacao;
using Infra;
using Xunit;

public class ImportarTests
{
    private static Retorno[] Ler(Solicitar caso, string linhas) =>
        new Importar(caso).Executar(new StringReader(linhas), "lia").ToArray();

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void MesmaDespesaPorDuasEntradas(bool arquivoPrimeiro)
    {
        var dados = new Memoria();
        var caso = new Solicitar(dados);
        const string linha = """{"despesa":41}""";
        if (arquivoPrimeiro) Assert.Equal(Situacao.Registrado, Ler(caso, linha).Single().Resultado);
        var direta = caso.Executar(41, "lia");
        Assert.Equal(arquivoPrimeiro ? Situacao.Repetido : Situacao.Registrado, direta.Situacao);
        Assert.Equal(Situacao.Repetido, Ler(caso, linha).Single().Resultado);
    }

    [Theory]
    [InlineData("null")]
    [InlineData("quebrou")]
    [InlineData("{}")]
    [InlineData("{\"despesa\":43,\"despesa\":41}")]
    [InlineData("{\"despesa\":0}")]
    [InlineData("{\"despesa\":41,\"operador\":\"rui\"}")]
    [InlineData("{\"despesa\":41,\"centavos\":1}")]
    public void LinhaRuimNaoConsomeDespesa(string invalida)
    {
        var dados = new Memoria();
        var linhas = Ler(new Solicitar(dados), invalida + "\n{\"despesa\":41}");
        Assert.Equal(new Retorno(1, null, null), linhas[0]);
        Assert.Equal(new Retorno(2, 41, Situacao.Registrado), linhas[1]);
    }

    [Fact]
    public void DistingueDonoDeAusencia()
    {
        var linhas = Ler(new Solicitar(new Memoria()), """
            {"despesa":42}
            {"despesa":999}
            """);
        Assert.Equal(Situacao.Proibido, linhas[0].Resultado);
        Assert.Equal(Situacao.Inexistente, linhas[1].Resultado);
    }
}
