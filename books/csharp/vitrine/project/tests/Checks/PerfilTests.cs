using Microsoft.AspNetCore.Mvc.Testing;
using System.Net.Http.Json;
using Xunit;

public class PerfilTests
{
    [Theory]
    [InlineData("off")]
    [InlineData("local")]
    [InlineData("redis")]
    public async Task Configuracao(string modo)
    {
        using var host = new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
            b.UseSetting("Dados", "provas").UseSetting("Cache", modo).UseSetting("Lote", "true"));
        using var http = host.CreateClient();
        var ct = TestContext.Current.CancellationToken;
        var itens = await http.GetFromJsonAsync<Item[]>("/busca/2", ct);
        Assert.Equal(await new Amostra().Ler(2, ct), itens);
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
