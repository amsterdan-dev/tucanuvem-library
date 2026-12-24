using Fluxo;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using System.Net.Http.Json;
using Xunit;

public class CaixaTests
{
    private static Aviso Novo() => new(Guid.NewGuid(), "Chegou", true);

    [Fact]
    public async Task RecusaExcessoSemDescartarPrimeiro()
    {
        var caixa = new Caixa(1);
        var primeiro = Novo();
        Assert.True(caixa.Tentar(primeiro));
        Assert.False(caixa.Tentar(Novo()));
        caixa.Fechar();
        var lidos = new List<Aviso>();
        await foreach (var a in caixa.Ler(TestContext.Current.CancellationToken))
            lidos.Add(a);
        Assert.Equal(primeiro, Assert.Single(lidos));
    }

    [Fact]
    public async Task EsperaPodeSerCancelada()
    {
        var caixa = new Caixa(1);
        caixa.Tentar(Novo());
        using var limite = new CancellationTokenSource();
        var espera = caixa.Esperar(Novo(), limite.Token).AsTask();
        Assert.False(espera.IsCompleted);
        limite.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => espera);
    }

    [Fact]
    public async Task DrenaNaOrdemAntesDeParar()
    {
        var caixa = new Caixa(2);
        var lote = new[] { Novo(), Novo() };
        var lidos = new List<Aviso>();
        foreach (var aviso in lote) caixa.Tentar(aviso);
        using var plantao = new Plantao(caixa, (a, _) =>
        {
            lidos.Add(a);
            return Task.CompletedTask;
        });
        var ct = TestContext.Current.CancellationToken;
        await plantao.StartAsync(ct);
        await plantao.StopAsync(ct);
        Assert.Equal(lote, lidos);
        Assert.False(caixa.Tentar(Novo()));
    }

    [Fact]
    public async Task EntregaForaDaChamada()
    {
        using var host = new WebApplicationFactory<Program>();
        using var provedor = RedeDeTeste.Ligar(host);
        var caixa = new Caixa(1);
        var a = Novo();
        using var plantao = new Plantao(caixa, provedor.GetRequiredService<Transporte>().Enviar);
        var ct = TestContext.Current.CancellationToken;
        caixa.Tentar(a);
        await plantao.StartAsync(ct);
        await plantao.StopAsync(ct);
        using var http = host.CreateClient();
        var h = await http.GetFromJsonAsync<Historico>($"/historico/{a.Id}", ct);
        Assert.Equal(1, h!.Efeitos);
    }
}
