using Fluxo;
using Xunit;

public class RoteiroTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task DuasPublicacoesUmEnvio(bool chave)
    {
        var ct = TestContext.Current.CancellationToken;
        using var lab = new Laboratorio();
        using var parceiro = new Parceiro();
        await using var mq = await Corretor.Criar(ct);
        var a = lab.Novo(chave);
        lab.Banco.Registrar(a);
        var saida = new Publicador(lab.Banco, mq.Fila);
        await Assert.ThrowsAsync<Interrupcao>(() => saida.Passo(ct, marco =>
        {
            if (marco == "depois") throw new Interrupcao();
        }));
        Assert.True(await saida.Passo(ct));
        Assert.Null(lab.Banco.Proximo());
        var entrada = new Consumidor(lab.Banco, mq.Fila, parceiro.Transporte);
        Assert.Equal("enviado", await entrada.Passo(ct));
        var reinicio = new Banco(lab.Caminho);
        Assert.Equal(new Registro(a, "concluido"), reinicio.Consultar(a.Id));
        var volta = new Consumidor(reinicio, mq.Fila, parceiro.Transporte);
        Assert.Equal("concluido", await volta.Passo(ct));
        Assert.Equal("vazio", await volta.Passo(ct));
        var h = await parceiro.Conferir(a.Id, ct);
        Assert.Equal(1, h.Tentativas);
        Assert.Equal(1, h.Efeitos);
    }
}
