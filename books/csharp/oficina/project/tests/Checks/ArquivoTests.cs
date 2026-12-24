using Aplicacao;
using Dados;
using Execucao;
using Orcamentos;
using Xunit;

public class ArquivoTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void OutroBalcaoVeUmaLiberacao(bool aceitePrimeiro)
    {
        using var lab = new Laboratorio();
        var id = lab.Balcao().Abrir(new Escopo("Caixa d'água", 25000)).Id;
        var garantia = new Parecer(id.ToString(), 1, "AUT");
        if (aceitePrimeiro) lab.Balcao().Aceitar(id, 1);
        lab.Balcao().Receber(id, garantia);
        var ontem = new Arquivo(lab.Banco).Obter(id);
        Assert.Equal(aceitePrimeiro, ontem.Foto.Liberada);
        Assert.Equal(aceitePrimeiro ? 2L : 1L, ontem.Controle);
        Assert.Equal(aceitePrimeiro, lab.VersoesLiberadas(id).Any());

        var hoje = lab.Balcao().Consultar(id);
        Assert.Equal(ontem.Foto, hoje);
        Assert.Equal(ontem, new Arquivo(lab.Banco).Obter(id));
        lab.Balcao().Aceitar(id, 1);
        lab.Balcao().Receber(id, garantia);

        var salvo = new Arquivo(lab.Banco).Obter(id);
        Assert.True(salvo.Foto.Liberada);
        Assert.Equal("Caixa d'água", salvo.Foto.Servico);
        Assert.Equal(2L, salvo.Controle);
        Assert.Equal(1, Assert.Single(lab.VersoesLiberadas(id)));
    }

    [Fact]
    public void AntigaNaoAutorizaANova()
    {
        using var lab = new Laboratorio();
        var balcao = lab.Balcao();
        var id = balcao.Abrir(new Escopo("Correia", 18000)).Id;
        balcao.Receber(id, new Parecer(id.ToString(), 1, "AUT"));
        balcao.Revisar(id, 1, new Escopo("Tensor", 18000));
        balcao.Aceitar(id, 2);
        Assert.Throws<ReferenciaIncompativel>(() =>
            balcao.Receber(id, new Parecer(id.ToString(), 1, "AUT")));
        Assert.Empty(lab.VersoesLiberadas(id));
        balcao.Receber(id, new Parecer(id.ToString(), 2, "AUT"));
        Assert.Equal(2, Assert.Single(lab.VersoesLiberadas(id)));
    }

    [Fact]
    public void SoOPrecoMudou()
    {
        using var lab = new Laboratorio();
        var balcao = lab.Balcao();
        var id = balcao.Abrir(new Escopo("Tensor", 18000)).Id;
        balcao.Aceitar(id, 1);
        balcao.Revisar(id, 1, new Escopo("Tensor", 18500));
        var ficha = lab.Balcao().Consultar(id);
        Assert.Equal(id, ficha.Id);
        Assert.Equal("Tensor", ficha.Servico);
        Assert.Equal(18500, ficha.Centavos);
        Assert.Equal(2, ficha.Versao);
        Assert.False(ficha.Aceita);
        Assert.False(ficha.Liberada);
        Assert.Empty(lab.VersoesLiberadas(id));
    }

    [Fact]
    public void AberturaNaoImportaDecisoes()
    {
        using var lab = new Laboratorio();
        var repo = new Arquivo(lab.Banco);
        var inicial = new Estado(Guid.NewGuid(), 1, "Correia", 18000, false, false);
        Assert.Throws<ArgumentException>(() => repo.Incluir(inicial with { Aceita = true, Coberta = true }));
        Assert.Throws<ArgumentException>(() => repo.Incluir(inicial with { Versao = 2 }));
        Assert.Throws<KeyNotFoundException>(() => repo.Obter(inicial.Id));
        repo.Incluir(inicial);
        Assert.Equal(new Leitura(inicial, 0), repo.Obter(inicial.Id));
    }

    [Fact]
    public void ReciboPreservaALiberacao()
    {
        using var lab = new Laboratorio();
        var balcao = lab.Balcao();
        var id = balcao.Abrir(new Escopo("Correia", 18000)).Id;
        balcao.Aceitar(id, 1);
        var garantia = new Parecer(id.ToString(), 1, "AUT");
        balcao.Receber(id, garantia);
        var repo = new Arquivo(lab.Banco);
        var antes = repo.Obter(id);
        Assert.Throws<ArgumentException>(() =>
            repo.Salvar(antes, antes.Foto with { Coberta = false }, null));
        Assert.Equal(antes.Foto, balcao.Receber(id, garantia));
        Assert.Equal(antes, repo.Obter(id));
        Assert.Equal(1, Assert.Single(lab.VersoesLiberadas(id)));
    }

    [Fact]
    public void ControleCertoNaoSubstituiAFotoLida()
    {
        using var lab = new Laboratorio();
        var balcao = lab.Balcao();
        var id = balcao.Abrir(new Escopo("Correia", 18000)).Id;
        balcao.Aceitar(id, 1);
        var repo = new Arquivo(lab.Banco);
        var antes = repo.Obter(id);
        var outra = antes with { Foto = antes.Foto with { Aceita = false } };
        Assert.Throws<ConflitoDeGravacao>(() =>
            repo.Salvar(outra, outra.Foto with { Coberta = true }, null));
        Assert.Equal(antes, repo.Obter(id));
        Assert.Empty(lab.VersoesLiberadas(id));
    }

    [Fact]
    public void ConsultaInexistenteNaoCriaAtendimento()
    {
        using var lab = new Laboratorio();
        Assert.Throws<KeyNotFoundException>(() => lab.Balcao().Consultar(Guid.NewGuid()));
    }
}
