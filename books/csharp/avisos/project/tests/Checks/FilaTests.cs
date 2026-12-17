using Fluxo;
using RabbitMQ.Client.Exceptions;
using Xunit;

public class FilaTests
{
    [Fact]
    public async Task ConfirmadoAindaPrecisaDeAck()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var lab = await Corretor.Criar(ct);
        var fila = lab.Fila;
        await fila.Publicar(fila.Nome, "aviso", ct);
        var item = await lab.Esperar(ct);
        Assert.Equal("aviso", item.Corpo);
        Assert.False(item.Reentregue);
        await fila.Confirmar(item, ct);
        Assert.Null(await fila.Obter(fila.Nome, ct));
    }

    [Fact]
    public async Task RetornaAoFecharSemAck()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var lab = await Corretor.Criar(ct);
        await lab.Fila.Publicar(lab.Fila.Nome, "pendente", ct);
        await lab.Esperar(ct);
        await lab.Reabrir(ct);
        var repetida = await lab.Esperar(ct);
        Assert.True(repetida.Reentregue);
        Assert.Equal("pendente", repetida.Corpo);
        await lab.Fila.Confirmar(repetida, ct);
    }

    [Fact]
    public async Task RotaInexistenteNaoValeComoEnvio()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var lab = await Corretor.Criar(ct);
        await Assert.ThrowsAsync<PublishReturnException>(() =>
            lab.Fila.Publicar(lab.Fila.Nome + ".ausente", "perdido", ct));
    }
}
