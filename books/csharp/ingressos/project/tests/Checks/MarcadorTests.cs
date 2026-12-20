using Xunit;

public class MarcadorTests
{
    private readonly Guid id = Guid.NewGuid();

    [Fact]
    public async Task SoDepois()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var fonte = Banco.Abrir("provas");
        var banco = new Banco(fonte);
        await banco.Adicionar(id, new(1, Guid.NewGuid(), 1, null), ct);
        await banco.Adicionar(id, new(2, Guid.NewGuid(), 4, null), ct);
        var novos = await banco.Listar(id, ct, 1);
        Assert.Equal(2, Assert.Single(novos).Versao);
    }

    [Fact]
    public async Task Salto()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var fonte = Banco.Abrir("provas");
        var banco = new Banco(fonte);
        var painel = new Projetor(fonte, banco);
        await banco.Adicionar(id, new(1, Guid.NewGuid(), 1, null), ct);
        await painel.Avancar(id, ct);
        await banco.Adicionar(id, new(3, Guid.NewGuid(), 3, null), ct);
        await Assert.ThrowsAsync<InvalidDataException>(() => painel.Avancar(id, ct));
        var antes = await painel.Ler(id, ct);
        Assert.Equal(1, antes.Versao);
        Assert.Equal([2, 3, 4], antes.Livres);
        await banco.Adicionar(id, new(2, Guid.NewGuid(), 2, null), ct);
        var depois = await painel.Avancar(id, ct);
        Assert.Equal(3, depois.Versao);
        Assert.Equal([4], depois.Livres);
    }

    [Fact]
    public async Task Concorrentes()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var fonte = Banco.Abrir("provas");
        var banco = new Banco(fonte);
        var painel = new Projetor(fonte, banco);
        await banco.Adicionar(id, new(1, Guid.NewGuid(), 3, null), ct);
        var mapas = await Task.WhenAll(Enumerable.Range(1, 6).Select(_ => painel.Avancar(id, ct)));
        Assert.All(mapas, mapa =>
        {
            Assert.Equal(1, mapa.Versao);
            Assert.Equal([1, 2, 4], mapa.Livres);
        });

        using var prazo = CancellationTokenSource.CreateLinkedTokenSource(ct);
        prazo.CancelAfter(TimeSpan.FromSeconds(30));
        var limite = prazo.Token;
        var leu = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var liberar = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var lento = new Projetor(fonte, banco)
        {
            DepoisDeLer = async () =>
            {
                leu.SetResult();
                await liberar.Task.WaitAsync(limite);
            }
        };
        await banco.Adicionar(id, new(2, Guid.NewGuid(), 1, null), limite);
        var primeiro = lento.Avancar(id, limite);
        Task<Mapa> segundo;
        try
        {
            await leu.Task.WaitAsync(limite);
            await banco.Adicionar(id, new(3, Guid.NewGuid(), 4, null), limite);
            await using var consulta = fonte.CreateCommand(
                "SELECT versao FROM mapas WHERE sessao=$1 FOR UPDATE NOWAIT");
            consulta.Parameters.AddWithValue(id);
            var erro = await Assert.ThrowsAsync<Npgsql.PostgresException>(() =>
                consulta.ExecuteScalarAsync(limite));
            Assert.Equal(Npgsql.PostgresErrorCodes.LockNotAvailable, erro.SqlState);
            segundo = painel.Avancar(id, limite);
        }
        finally { liberar.TrySetResult(); }

        Assert.Equal(2, (await primeiro).Versao);
        Assert.Equal(3, (await segundo).Versao);
        var salvo = await painel.Ler(id, limite);
        Assert.Equal(3, salvo.Versao);
        Assert.Equal([2], salvo.Livres);
    }
}
