using Aplicacao;
using Execucao;
using Orcamentos;
using Xunit;

public class RecepcaoTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void UmaVersaoDuasEscritasUmaLiberacao(bool aceitePrimeiro)
    {
        var dados = new Memoria();
        var balcao = new Recepcao(dados);
        var id = balcao.Abrir(new Escopo("Correia", 18000)).Id;
        var mensagem = new Parecer(id.ToString(), 1, "AUT");
        if (aceitePrimeiro) balcao.Aceitar(id, 1);
        balcao.Receber(id, mensagem);
        balcao.Aceitar(id, 1);
        balcao.Receber(id, mensagem);

        var leitura = dados.Obter(id);
        Assert.Equal(1, leitura.Foto.Versao);
        Assert.Equal(2L, leitura.Controle);
        Assert.True(leitura.Foto.Liberada);
        Assert.Equal(new ReparoLiberado(id, 1), Assert.Single(dados.Fatos));
    }

    [Fact]
    public void PendenciaNaoConsomeGravacao()
    {
        var dados = new Memoria();
        var balcao = new Recepcao(dados);
        var id = balcao.Abrir(new Escopo("Correia", 18000)).Id;
        balcao.Receber(id, new Parecer(id.ToString(), 1, "PEN"));
        Assert.Equal(0L, dados.Obter(id).Controle);
        Assert.Empty(dados.Fatos);
    }

    [Fact]
    public void LeituraAntigaNaoApagaAceite()
    {
        var dados = new Memoria();
        var balcao = new Recepcao(dados);
        var id = balcao.Abrir(new Escopo("Correia", 18000)).Id;
        var antiga = dados.Obter(id);
        balcao.Aceitar(id, 1);
        Assert.Throws<ConflitoDeGravacao>(() =>
            dados.Salvar(antiga, antiga.Foto with { Coberta = true }, null));
        Assert.True(balcao.Consultar(id).Aceita);
    }
}
