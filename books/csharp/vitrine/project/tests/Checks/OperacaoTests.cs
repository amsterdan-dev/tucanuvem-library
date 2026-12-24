using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

public class OperacaoTests
{
    [Theory]
    [InlineData("provas", 200)]
    [InlineData("inexistente", 503)]
    public async Task BancoAfetaProntidao(string banco, int esperado)
    {
        using var host = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(b => b.UseSetting("Dados", banco));
        using var http = host.CreateClient();
        var ct = TestContext.Current.CancellationToken;
        using var vivo = await http.GetAsync("/vivo", ct);
        using var pronto = await http.GetAsync("/pronto", ct);
        Assert.Equal(HttpStatusCode.OK, vivo.StatusCode);
        Assert.Equal(esperado, (int)pronto.StatusCode);
    }

    private sealed class Bloqueio : IBusca
    {
        public TaskCompletionSource Entrou { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public TaskCompletionSource Sair { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public async Task<Item[]> Ler(int loja, CancellationToken ct)
        {
            Entrou.TrySetResult();
            await Sair.Task.WaitAsync(ct);
            return [];
        }
    }

    [Fact]
    public async Task RecusaExcesso()
    {
        var trava = new Bloqueio();
        using var host = new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
        {
            b.UseSetting("Dados", "provas").UseSetting("Vagas", "1");
            b.ConfigureServices(s => s.AddSingleton<IBusca>(trava));
        });
        using var http = host.CreateClient();
        using var prazo = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        prazo.CancelAfter(TimeSpan.FromSeconds(6));
        var primeira = http.GetAsync("/busca/1", prazo.Token);
        try
        {
            await trava.Entrou.Task.WaitAsync(prazo.Token);
            using var excesso = await http.GetAsync("/busca/2", prazo.Token);
            Assert.Equal(HttpStatusCode.TooManyRequests, excesso.StatusCode);
        }
        finally { trava.Sair.TrySetResult(); }
        using var aceita = await primeira;
        Assert.Equal(HttpStatusCode.OK, aceita.StatusCode);
        using var seguinte = await http.GetAsync("/busca/2", prazo.Token);
        Assert.Equal(HttpStatusCode.OK, seguinte.StatusCode);
    }
}
