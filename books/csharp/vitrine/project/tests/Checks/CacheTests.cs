using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

public sealed class Origem : IBusca
{
    public int Leituras;
    public int Preco = 1001;
    public TaskCompletionSource? Pausa;

    public async Task<Item[]> Ler(int loja, CancellationToken ct)
    {
        Interlocked.Increment(ref Leituras);
        if (Pausa is not null) await Pausa.Task.WaitAsync(ct);
        return [new Item(1, Preco + loja - 1)];
    }
}

public class CacheTests
{
    private static ServiceProvider Criar()
    {
        var servicos = new ServiceCollection();
        servicos.AddHybridCache();
        return servicos.BuildServiceProvider();
    }

    [Fact]
    public async Task FrioQuenteEAntigo()
    {
        using var app = Criar();
        var ct = TestContext.Current.CancellationToken;
        var baseDados = new Origem();
        var busca = new Guardada(baseDados, app.GetRequiredService<HybridCache>(), "x", TimeSpan.FromMinutes(1));
        Assert.Equal(1001, (await busca.Ler(1, ct))[0].Centavos);
        baseDados.Preco = 4001;
        Assert.Equal(1001, (await busca.Ler(1, ct))[0].Centavos);
        Assert.Equal(1, baseDados.Leituras);
        await busca.Invalidar(1, ct);
        Assert.Equal(4001, (await busca.Ler(1, ct))[0].Centavos);
        Assert.Equal(2, baseDados.Leituras);
    }

    [Fact]
    public async Task LojasSeparadas()
    {
        using var app = Criar();
        var ct = TestContext.Current.CancellationToken;
        var origem = new Origem();
        var cache = app.GetRequiredService<HybridCache>();
        var busca = new Guardada(origem, cache, "x", TimeSpan.FromMinutes(1));
        Assert.Equal(1001, (await busca.Ler(1, ct))[0].Centavos);
        Assert.Equal(1002, (await busca.Ler(2, ct))[0].Centavos);

        origem.Preco = 4001;
        await busca.Invalidar(1, ct);
        Assert.Equal(4001, (await busca.Ler(1, ct))[0].Centavos);
        Assert.Equal(1002, (await busca.Ler(2, ct))[0].Centavos);
        Assert.Equal(3, origem.Leituras);

        var outra = new Guardada(origem, cache, "y", TimeSpan.FromMinutes(1));
        Assert.Equal(4002, (await outra.Ler(2, ct))[0].Centavos);
        Assert.Equal(4, origem.Leituras);
    }

    [Fact]
    public async Task UmaFabricacao()
    {
        using var app = Criar();
        var ct = TestContext.Current.CancellationToken;
        var dados = new Origem { Pausa = new(TaskCreationOptions.RunContinuationsAsynchronously) };
        var busca = new Guardada(dados, app.GetRequiredService<HybridCache>(), "x", TimeSpan.FromMinutes(1));
        var tarefas = Enumerable.Range(1, 10).Select(_ => busca.Ler(1, ct)).ToArray();
        dados.Pausa.SetResult();
        await Task.WhenAll(tarefas);
        Assert.Equal(1, dados.Leituras);
    }

    [Fact]
    public async Task Expira()
    {
        using var app = Criar();
        var ct = TestContext.Current.CancellationToken;
        var dados = new Origem();
        var busca = new Guardada(dados, app.GetRequiredService<HybridCache>(), "x", TimeSpan.FromSeconds(1));
        await busca.Ler(1, ct);
        dados.Preco = 6001;
        using var prazo = CancellationTokenSource.CreateLinkedTokenSource(ct);
        prazo.CancelAfter(TimeSpan.FromSeconds(8));
        while ((await busca.Ler(1, prazo.Token))[0].Centavos != 6001)
            await Task.Delay(100, prazo.Token);
        Assert.Equal(2, dados.Leituras);
    }
}
