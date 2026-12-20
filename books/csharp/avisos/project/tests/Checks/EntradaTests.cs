using Fluxo;
using Xunit;

public class EntradaTests
{
    [Theory]
    [InlineData(true, "aceito", 2, "concluido")]
    [InlineData(true, "gravado", 1, "concluido")]
    [InlineData(false, "aceito", 1, "incerto")]
    [InlineData(false, "gravado", 1, "concluido")]
    public async Task InterrupcaoAntesDoAck(bool chave, string ponto, int tentativas, string estado)
    {
        var ct = TestContext.Current.CancellationToken;
        using var lab = new Laboratorio();
        using var parceiro = new Parceiro();
        await using var mq = await Corretor.Criar(ct);
        var a = lab.Novo(chave);
        lab.Banco.Registrar(a);
        await new Publicador(lab.Banco, mq.Fila).Passo(ct);
        var cliente = new Consumidor(lab.Banco, mq.Fila, parceiro.Transporte);
        await Assert.ThrowsAsync<Interrupcao>(() => cliente.Passo(ct, marco =>
        {
            if (marco == ponto) throw new Interrupcao();
        }));
        await mq.Reabrir(ct);
        var volta = new Consumidor(new Banco(lab.Caminho), mq.Fila, parceiro.Transporte);
        using var prazo = CancellationTokenSource.CreateLinkedTokenSource(ct);
        prazo.CancelAfter(TimeSpan.FromSeconds(8));
        while (await volta.Passo(prazo.Token) == "vazio")
            await Task.Delay(50, prazo.Token);
        Assert.Equal("vazio", await volta.Passo(ct));
        Assert.Equal(estado, lab.Banco.Consultar(a.Id)!.Estado);
        var h = await parceiro.Conferir(a.Id, ct);
        Assert.Equal(tentativas, h.Tentativas);
        Assert.Equal(1, h.Efeitos);
    }

    [Fact]
    public async Task UmaSoReservaSemChaveAutorizaEnvio()
    {
        using var lab = new Laboratorio();
        var ct = TestContext.Current.CancellationToken;
        var inicio = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var aviso = lab.Novo(false);
        async Task<string> Reservar()
        {
            var banco = new Banco(lab.Caminho);
            await inicio.Task.WaitAsync(ct);
            return banco.Reservar(aviso);
        }

        var primeira = Reservar();
        var segunda = Reservar();
        inicio.SetResult();
        var resultados = await Task.WhenAll(primeira, segunda);
        Assert.Equal(new[] { "enviar", "incerto" }, resultados.Order(StringComparer.Ordinal));
        Assert.Equal("incerto", new Banco(lab.Caminho).Reservar(aviso));
    }

    [Fact]
    public void MesmoIdComOutroTextoFalha()
    {
        using var lab = new Laboratorio();
        var a = lab.Novo();
        Assert.Equal("enviar", lab.Banco.Reservar(a));
        Assert.Throws<IdentidadeDivergente>(() => lab.Banco.Reservar(a with { Texto = "Troca" }));
        lab.Banco.Concluir(a.Id);

        var volta = new Banco(lab.Caminho);
        Assert.Equal("concluido", volta.Reservar(a));
        Assert.Throws<IdentidadeDivergente>(() => volta.Reservar(a with { Texto = "Troca" }));
        Assert.Throws<IdentidadeDivergente>(() => volta.Reservar(a with { ComChave = false }));
        Assert.Equal(new Registro(a, "concluido"), volta.Consultar(a.Id));
    }
}
