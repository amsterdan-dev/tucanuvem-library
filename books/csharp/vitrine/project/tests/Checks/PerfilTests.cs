using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.StackExchangeRedis;
using Microsoft.Extensions.DependencyInjection;
using System.Net.Http.Json;
using Xunit;

public class PerfilTests
{
    private sealed class Contador : IEstoque
    {
        public int Chamadas { get; private set; }
        public Task<Posicao[]> Disponiveis(Posicao[] pedido, CancellationToken ct)
        {
            Chamadas++;
            return Task.FromResult(pedido);
        }
    }

    [Theory]
    [InlineData("off")]
    [InlineData("local")]
    [InlineData("redis")]
    public async Task Configuracao(string modo)
    {
        var estoque = new Contador();
        var prefixo = $"perfil:{Guid.NewGuid()}:";
        WebApplicationFactory<Program> Servidor() =>
            new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
            {
                b.UseSetting("Dados", "provas").UseSetting("Cache", modo).UseSetting("Lote", "true");
                b.ConfigureServices(s =>
                {
                    s.AddSingleton<IEstoque>(estoque);
                    s.PostConfigure<RedisCacheOptions>(o => o.InstanceName = prefixo);
                });
            });

        var ct = TestContext.Current.CancellationToken;
        var esperado = await new Amostra().Ler(2, ct);
        async Task Buscar(HttpClient http) =>
            Assert.Equal(esperado, await http.GetFromJsonAsync<Item[]>("/busca/2", ct));

        using var a = Servidor();
        using var cliente = a.CreateClient();
        await Buscar(cliente);
        Assert.Equal(1, estoque.Chamadas);
        await Buscar(cliente);
        Assert.Equal(modo == "off" ? 2 : 1, estoque.Chamadas);

        var redis = a.Services.GetService<IDistributedCache>();
        Assert.Equal(modo == "redis", redis is RedisCache);
        const string chave = "provas:busca:v1:2";
        try
        {
            if (modo == "redis")
            {
                using var prazo = CancellationTokenSource.CreateLinkedTokenSource(ct);
                prazo.CancelAfter(TimeSpan.FromSeconds(5));
                while (await redis!.GetAsync(chave, prazo.Token) is null)
                    await Task.Delay(25, prazo.Token);
            }
            using var b = Servidor();
            using var vizinho = b.CreateClient();
            await Buscar(vizinho);
            Assert.Equal(modo switch { "off" => 3, "local" => 2, _ => 1 }, estoque.Chamadas);
        }
        finally
        {
            if (modo == "redis") await redis!.RemoveAsync(chave, CancellationToken.None);
        }
    }

    [Fact]
    public void FalhaAoIniciar()
    {
        using var host = new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
            b.UseSetting("Dados", "provas").UseSetting("Cache", "redsi"));
        var erro = Assert.Throws<InvalidOperationException>(() => host.CreateClient());
        Assert.Contains("Modo de cache", erro.Message);
    }
}
