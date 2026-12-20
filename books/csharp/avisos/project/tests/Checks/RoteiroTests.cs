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
        var primeiro = lab.Novo(chave) with { Texto = "Consulta às oito" };
        var a = lab.Novo(chave);
        lab.Banco.Registrar(primeiro);
        lab.Banco.Registrar(a);
        var saida = new Publicador(lab.Banco, mq.Fila);
        Assert.Equal(primeiro.Id, lab.Banco.Proximo()!.Id);
        Assert.True(await saida.Passo(ct));
        Assert.Equal(a.Id, lab.Banco.Proximo()!.Id);
        await Assert.ThrowsAsync<Interrupcao>(() => saida.Passo(ct, marco =>
        {
            if (marco == "depois") throw new Interrupcao();
        }));
        Assert.True(await saida.Passo(ct));
        Assert.Null(lab.Banco.Proximo());
        var entrada = new Consumidor(lab.Banco, mq.Fila, parceiro.Transporte);
        Assert.Equal("enviado", await entrada.Passo(ct));
        Assert.Equal(new Registro(primeiro, "concluido"), lab.Banco.Consultar(primeiro.Id));
        Assert.Null(lab.Banco.Consultar(a.Id));
        Assert.Equal("enviado", await entrada.Passo(ct));
        var reinicio = new Banco(lab.Caminho);
        Assert.Equal(new Registro(a, "concluido"), reinicio.Consultar(a.Id));
        var volta = new Consumidor(reinicio, mq.Fila, parceiro.Transporte);
        Assert.Equal("concluido", await volta.Passo(ct));
        Assert.Equal("vazio", await volta.Passo(ct));
        var anterior = await parceiro.Conferir(primeiro.Id, ct);
        Assert.Equal(1, anterior.Tentativas);
        Assert.Equal(1, anterior.Efeitos);
        var h = await parceiro.Conferir(a.Id, ct);
        Assert.Equal(1, h.Tentativas);
        Assert.Equal(1, h.Efeitos);
    }
}
