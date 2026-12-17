using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

public class BuscaTests
{
    [Theory]
    [InlineData(1, 1001)]
    [InlineData(2, 2001)]
    public async Task CincoNaOrdem(int loja, int primeiro)
    {
        using var servidor = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(b => b.UseSetting("Dados", "provas"));
        using var http = servidor.CreateClient();
        var itens = await http.GetFromJsonAsync<Item[]>($"/busca/{loja}",
            TestContext.Current.CancellationToken);
        Assert.Equal(5, itens!.Length);
        for (int i = 0; i < 5; i++)
            Assert.Equal(new Item(i + 1, primeiro + i), itens[i]);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(3)]
    public async Task RecusaLoja(int loja)
    {
        using var servidor = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(b => b.UseSetting("Dados", "provas"));
        using var http = servidor.CreateClient();
        using var resposta = await http.GetAsync($"/busca/{loja}", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
    }
}
