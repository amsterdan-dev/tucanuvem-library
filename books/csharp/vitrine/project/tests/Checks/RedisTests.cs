using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

public class RedisTests
{
    private static ServiceProvider Criar()
    {
        var s = new ServiceCollection();
        s.AddLogging();
        s.UsarRedis();
        s.AddHybridCache();
        return s.BuildServiceProvider();
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public async Task DuasMemorias(int loja)
    {
        var ct = TestContext.Current.CancellationToken;
        await using var um = Criar();
        await using var dois = Criar();
        var prefixo = "teste-" + Guid.NewGuid();
        var dados = new Origem();
        Guardada Instancia(ServiceProvider s) =>
            new(dados, s.GetRequiredService<HybridCache>(), prefixo, TimeSpan.FromMinutes(1));
        var a = Instancia(um);
        var b = Instancia(dois);
        async Task EsperarRedis()
        {
            using var prazo = CancellationTokenSource.CreateLinkedTokenSource(ct);
            prazo.CancelAfter(TimeSpan.FromSeconds(5));
            var redis = um.GetRequiredService<IDistributedCache>();
            while (await redis.GetAsync($"{prefixo}:busca:v1:{loja}", prazo.Token) is null)
                await Task.Delay(25, prazo.Token);
        }
        try
        {
            var antigo = (await a.Ler(loja, ct)).Single();
            await EsperarRedis();
            dados.Preco = 9000;
            Assert.Equal(antigo, (await b.Ler(loja, ct)).Single());
            Assert.Equal(1, dados.Leituras);
            await a.Invalidar(loja, ct);
            var novo = (await a.Ler(loja, ct)).Single();
            await EsperarRedis();
            Assert.NotEqual(antigo, novo);
            Assert.Equal(antigo, (await b.Ler(loja, ct)).Single());
            Assert.Equal(2, dados.Leituras);
            await using var tres = Criar();
            var c = Instancia(tres);
            Assert.Equal(novo, (await c.Ler(loja, ct)).Single());
            Assert.Equal(2, dados.Leituras);
            await b.Invalidar(loja, ct);
            Assert.Equal(novo, (await b.Ler(loja, ct)).Single());
            Assert.Equal(3, dados.Leituras);
            await EsperarRedis();
        }
        finally { await a.Invalidar(loja, CancellationToken.None); }
    }
}
