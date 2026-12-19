using Fluxo;
using Xunit;

public class PublicadorTests
{
    [Theory]
    [InlineData("antes", 1)]
    [InlineData("depois", 2)]
    public async Task RetomaNaJanelaCerta(string ponto, int copias)
    {
        var ct = TestContext.Current.CancellationToken;
        using var lab = new Laboratorio();
        await using var mq = await Corretor.Criar(ct);
        lab.Banco.Registrar(lab.Novo());
        var pendente = lab.Banco.Proximo()!;
        var envio = new Publicador(lab.Banco, mq.Fila);
        await Assert.ThrowsAsync<Interrupcao>(() => envio.Passo(ct, marco =>
        {
            if (marco == ponto) throw new Interrupcao();
        }));
        Assert.Equal(pendente, lab.Banco.Proximo());

        await mq.Reabrir(ct);
        var volta = new Publicador(new Banco(lab.Caminho), mq.Fila);
        Assert.True(await volta.Passo(ct));
        Assert.False(await volta.Passo(ct));
        for (int i = 0; i < copias; i++)
        {
            var item = await mq.Esperar(ct);
            Assert.Equal(pendente.Corpo, item.Corpo);
            Assert.False(item.Reentregue);
            await mq.Fila.Confirmar(item, ct);
        }
        Assert.Null(await mq.Fila.Obter(mq.Fila.Nome, ct));
    }

    [Fact]
    public async Task VazioNaoPublica()
    {
        var ct = TestContext.Current.CancellationToken;
        using var lab = new Laboratorio();
        await using var mq = await Corretor.Criar(ct);
        var envio = new Publicador(lab.Banco, mq.Fila);
        Assert.False(await envio.Passo(ct));
    }
}

public sealed class Interrupcao : Exception;
