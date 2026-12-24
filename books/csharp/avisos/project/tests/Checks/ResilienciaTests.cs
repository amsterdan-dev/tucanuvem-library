using System.Net;
using Fluxo;
using Microsoft.Extensions.DependencyInjection;
using Polly.CircuitBreaker;
using Xunit;

public class ResilienciaTests
{
    private sealed class Roteiro(params int[] estados) : HttpMessageHandler
    {
        public List<string?> Chaves { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage pedido, CancellationToken ct)
        {
            var codigo = estados[Math.Min(Chaves.Count, estados.Length - 1)];
            Chaves.Add(pedido.Headers.TryGetValues("Idempotency-Key", out var itens) ? itens.Single() : null);
            if (codigo == 0) await Task.Delay(Timeout.Infinite, ct);
            return new HttpResponseMessage((HttpStatusCode)codigo);
        }
    }

    private static ServiceProvider Montar(Roteiro roteiro)
    {
        var servicos = new ServiceCollection().AdicionarEnvio(new Uri("http://local/"));
        foreach (var nome in new[] { "simples", "seguro" })
            servicos.AddHttpClient(nome).ConfigurePrimaryHttpMessageHandler(() => roteiro);
        return servicos.BuildServiceProvider();
    }

    [Theory]
    [InlineData(503)]
    [InlineData(429)]
    [InlineData(0)]
    public async Task RepeteComMesmaChave(int primeira)
    {
        using var roteiro = new Roteiro(primeira, 200);
        using var provedor = Montar(roteiro);
        var aviso = new Aviso(Guid.NewGuid(), "Fila 3", true);
        await provedor.GetRequiredService<Transporte>().Enviar(aviso, TestContext.Current.CancellationToken);
        Assert.Equal(2, roteiro.Chaves.Count);
        Assert.All(roteiro.Chaves, chave => Assert.Equal(aviso.Id.ToString(), chave));
    }

    [Theory]
    [InlineData(503, false)]
    [InlineData(400, true)]
    [InlineData(202, false)]
    [InlineData(202, true)]
    public async Task NaoRepete(int codigo, bool segura)
    {
        using var roteiro = new Roteiro(codigo, 200);
        using var provedor = Montar(roteiro);
        var envio = provedor.GetRequiredService<Transporte>();
        await Assert.ThrowsAsync<HttpRequestException>(() =>
            envio.Enviar(new Aviso(Guid.NewGuid(), "Oi", segura), TestContext.Current.CancellationToken));
        Assert.Single(roteiro.Chaves);
    }

    [Fact]
    public async Task AbreCircuitoAposTresFalhas()
    {
        using var roteiro = new Roteiro(503);
        using var provedor = Montar(roteiro);
        var envio = provedor.GetRequiredService<Transporte>();
        var aviso = new Aviso(Guid.NewGuid(), "Fila 3", true);
        var ct = TestContext.Current.CancellationToken;
        await Assert.ThrowsAsync<HttpRequestException>(() => envio.Enviar(aviso, ct));
        await Assert.ThrowsAnyAsync<BrokenCircuitException>(() => envio.Enviar(aviso, ct));
        Assert.Equal(3, roteiro.Chaves.Count);
    }
}
