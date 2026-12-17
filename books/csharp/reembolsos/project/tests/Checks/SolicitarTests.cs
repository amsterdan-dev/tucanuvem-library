using Aplicacao.Solicitacoes;
using Dominio;
using Infra;
using Xunit;

public class SolicitarTests
{
    [Theory]
    [InlineData(41, 4280)]
    [InlineData(43, 870)]
    public void CompartilhaAEscritaEntreInstancias(int codigo, int valor)
    {
        var dados = new Memoria();
        var a = new Solicitar(dados).Executar(codigo, "lia");
        var b = new Solicitar(dados).Executar(codigo, "lia");
        Assert.Equal(new Resposta(Situacao.Registrado, new Lancamento(codigo, valor)), a);
        Assert.Equal(new Resposta(Situacao.Repetido), b);
    }

    private sealed class Disputa : IRegistro
    {
        public Despesa? Obter(int codigo) => new(codigo, "lia", 4280);
        public bool TentarGravar(Lancamento item, string operador, Canal canal) => false;
    }

    [Fact]
    public void PerdeuNaGravacao()
    {
        var resultado = new Solicitar(new Disputa()).Executar(41, "lia");
        Assert.Equal(Situacao.Repetido, resultado.Situacao);
        Assert.Null(resultado.Item);
    }

    [Fact]
    public void SemCadastroNaoGeraLancamento() =>
        Assert.Equal(Situacao.Inexistente, new Solicitar(new Memoria()).Executar(99, "lia").Situacao);
}
