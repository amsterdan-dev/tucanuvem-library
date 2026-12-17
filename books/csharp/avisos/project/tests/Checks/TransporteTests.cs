using System.Net.Http.Json;
using Fluxo;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

internal static class RedeDeTeste
{
    public static ServiceProvider Ligar(WebApplicationFactory<Program> host)
    {
        var servicos = new ServiceCollection();
        foreach (var nome in new[] { "simples", "seguro" })
            servicos.AddHttpClient(nome, c => c.BaseAddress = new Uri("http://local/"))
                .ConfigurePrimaryHttpMessageHandler(() => host.Server.CreateHandler());
        servicos.AddSingleton<Transporte>();
        return servicos.BuildServiceProvider();
    }
}

public class TransporteTests
{
    [Theory]
    [InlineData(true, 1)]
    [InlineData(false, 2)]
    public async Task PropagaIdentidade(bool chave, int efeitos)
    {
        using var host = new WebApplicationFactory<Program>();
        using var escopo = RedeDeTeste.Ligar(host);
        var envio = escopo.GetRequiredService<Transporte>();
        var aviso = new Aviso(Guid.NewGuid(), "Sala 7", chave);
        var ct = TestContext.Current.CancellationToken;
        await envio.Enviar(aviso, ct);
        await envio.Enviar(aviso, ct);
        using var http = host.CreateClient();
        var h = await http.GetFromJsonAsync<Historico>($"/historico/{aviso.Id}", ct);
        Assert.Equal(chave, h!.ComChave);
        Assert.Equal(efeitos, h.Efeitos);
        Assert.Equal("Sala 7", h.Texto);
    }

    [Fact]
    public async Task CancelamentoChegaAoCliente()
    {
        using var host = new WebApplicationFactory<Program>();
        using var escopo = RedeDeTeste.Ligar(host);
        var envio = escopo.GetRequiredService<Transporte>();
        using var limite = new CancellationTokenSource();
        limite.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            envio.Enviar(new Aviso(Guid.NewGuid(), "Oi", false), limite.Token));
    }
}
