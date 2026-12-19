using Aplicacao;
using Dados;
using Orcamentos;
using Xunit;

public class PainelTests
{
    [Fact]
    public void PainelPodeAtrasarSemDesfazerDecisao()
    {
        using var lab = new Laboratorio();
        var balcao = lab.Balcao();
        var painel = new Painel(lab.Banco);
        var id = balcao.Abrir(new Escopo("Tensor", 18500)).Id;
        balcao.Aceitar(id, 1);
        Assert.Equal(0, painel.Atualizar());
        balcao.Receber(id, new Parecer(id.ToString(), 1, "AUT"));

        Assert.True(balcao.Consultar(id).Liberada);
        Assert.Empty(painel.Ler());
        Assert.Equal(1, painel.Atualizar());
        Assert.Equal(0, painel.Atualizar());
        Assert.Equal(new Cartao(id, 1), Assert.Single(painel.Ler()));
    }

    [Fact]
    public void ReconstroiSomenteLiberacoesConfirmadas()
    {
        using var lab = new Laboratorio();
        var balcao = lab.Balcao();
        var painel = new Painel(lab.Banco);
        var id = balcao.Abrir(new Escopo("Correia", 18000)).Id;
        balcao.Revisar(id, 1, new Escopo("Tensor", 18500));
        balcao.Receber(id, new Parecer(id.ToString(), 2, "AUT"));
        balcao.Aceitar(id, 2);
        balcao.Abrir(new Escopo("Bomba", 40000));
        painel.Atualizar();
        using var db = lab.Banco.Abrir();
        using var cmd = db.CreateCommand();
        cmd.CommandText = "DELETE FROM painel";
        cmd.ExecuteNonQuery();
        Assert.Empty(painel.Ler());
        var ficha = new Arquivo(lab.Banco).Obter(id);
        Assert.Equal(1, painel.Atualizar());
        Assert.Equal(new Cartao(id, 2), Assert.Single(painel.Ler()));
        Assert.Equal(ficha, new Arquivo(lab.Banco).Obter(id));
        Assert.Equal(2, Assert.Single(lab.VersoesLiberadas(id)));
    }
}
