using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

public class EdicaoTests
{
    [Fact]
    public async Task SemMigracao()
    {
        using var host = new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
            b.UseSetting("Dados", "provas").UseSetting("Nova", "true"));
        using var http = host.CreateClient();
        using var r = await http.GetAsync("/pronto", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.ServiceUnavailable, r.StatusCode);
    }

    [Fact]
    public void ContratosSeparados()
    {
        var v1 = new Edicao(false);
        var v2 = new Edicao(true);
        Assert.NotEqual(v1.Prefixo("loja"), v2.Prefixo("loja"));
        var item = new Item(1, 1001);
        var opcoes = JsonSerializerOptions.Web;
        Assert.False(JsonSerializer.SerializeToElement(item, opcoes).TryGetProperty("revisao", out _));
        var novo = item with { Revisao = 2 };
        Assert.Equal(2, JsonSerializer.SerializeToElement(novo, opcoes).GetProperty("revisao").GetInt32());
    }
}
