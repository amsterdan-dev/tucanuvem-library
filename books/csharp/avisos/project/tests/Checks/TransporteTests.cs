using System.Net.Http.Json;
using Fluxo;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

public class TransporteTests
{
    [Theory]
    [InlineData(true, 1)]
    [InlineData(false, 2)]
    public async Task PropagaIdentidade(bool chave, int efeitos)
    {
        using var host = new WebApplicationFactory<Program>();
        var servicos = new ServiceCollection().AdicionarEnvio(new Uri("http://local/"));
        foreach (var nome in new[] { "simples", "seguro" })
            servicos.AddHttpClient(nome).ConfigurePrimaryHttpMessageHandler(() => host.Server.CreateHandler());
        using var escopo = servicos.BuildServiceProvider();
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
        var servicos = new ServiceCollection().AdicionarEnvio(new Uri("http://local/"));
        servicos.AddHttpClient("simples").ConfigurePrimaryHttpMessageHandler(() => host.Server.CreateHandler());
        using var escopo = servicos.BuildServiceProvider();
        var envio = escopo.GetRequiredService<Transporte>();
        using var limite = new CancellationTokenSource();
        limite.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            envio.Enviar(new Aviso(Guid.NewGuid(), "Oi", false), limite.Token));
    }
}
