using Fluxo;
using Xunit;

public class ConciliacaoTests
{
    [Theory]
    [InlineData(0, "incerto")]
    [InlineData(1, "concluido")]
    [InlineData(2, "revisar")]
    public async Task ConsultaSemReenviar(int quantidade, string esperado)
    {
        var ct = TestContext.Current.CancellationToken;
        using var lab = new Laboratorio();
        using var remoto = new Parceiro();
        var a = lab.Novo(false);
        Assert.Equal("enviar", lab.Banco.Reservar(a));
        for (int i = 0; i < quantidade; i++) await remoto.Transporte.Enviar(a, ct);
        var servico = new Conciliar(lab.Banco, remoto.Transporte);
        Assert.Equal(esperado, await servico.Executar(a.Id, ct));
        Assert.Equal(esperado, await servico.Executar(a.Id, ct));
        var estado = lab.Banco.Consultar(a.Id)!.Estado;
        Assert.Equal(quantidade == 1 ? "concluido" : "incerto", estado);
        if (quantidade > 0)
            Assert.Equal(quantidade, (await remoto.Conferir(a.Id, ct)).Tentativas);
    }

    [Fact]
    public async Task DivergenciaExigeRevisao()
    {
        var ct = TestContext.Current.CancellationToken;
        using var lab = new Laboratorio();
        using var remoto = new Parceiro();
        var a = lab.Novo(false);
        lab.Banco.Reservar(a);
        await remoto.Transporte.Enviar(a with { Texto = "Diferente" }, ct);
        var servico = new Conciliar(lab.Banco, remoto.Transporte);
        Assert.Equal("revisar", await servico.Executar(a.Id, ct));
        Assert.Equal("incerto", lab.Banco.Consultar(a.Id)!.Estado);
    }
}
