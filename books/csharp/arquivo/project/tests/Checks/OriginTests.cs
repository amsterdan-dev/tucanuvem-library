using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

public class OriginTests
{
    [Theory]
    [InlineData("https://painel.arquivo.test", true)]
    [InlineData("https://outro.arquivo.test", false)]
    [InlineData("https://painel.arquivo.test:9443", false)]
    public async Task NegociacaoDeOrigem(string origin, bool approved)
    {
        await using var lab = new Lab();
        using var http = lab.Browser();
        using var preflight = new HttpRequestMessage(HttpMethod.Options, "/documentos/1/titulo");
        preflight.Headers.Add("Origin", origin);
        preflight.Headers.Add("Access-Control-Request-Method", "POST");
        preflight.Headers.Add("Access-Control-Request-Headers", "content-type,x-csrf");
        using var result = await http.SendAsync(preflight, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.NoContent, result.StatusCode);
        var allowed = result.Headers.TryGetValues("Access-Control-Allow-Origin", out var values);
        Assert.Equal(approved, allowed);
        if (approved)
        {
            Assert.Equal(origin, Assert.Single(values!));
            string[] Allowed(string name) => result.Headers.GetValues(name)
                .SelectMany(v => v.Split(',', StringSplitOptions.TrimEntries))
                .Select(v => v.ToLowerInvariant()).Order().ToArray();
            Assert.Equal(new[] { "get", "post" }, Allowed("Access-Control-Allow-Methods"));
            Assert.Equal(new[] { "content-type", "x-csrf" }, Allowed("Access-Control-Allow-Headers"));
            Assert.Equal("true", Assert.Single(
                result.Headers.GetValues("Access-Control-Allow-Credentials")));
        }
    }

    [Fact]
    public async Task OrigemPermitidaNaoSubstituiProtecaoDoPedido()
    {
        await using var lab = new Lab();
        using var http = lab.Browser();
        http.DefaultRequestHeaders.Add("Origin", "https://painel.arquivo.test");
        using var login = await http.Post("/conta/entrar", await lab.Invite("ana"));
        Assert.Equal(HttpStatusCode.NoContent, login.StatusCode);
        var ct = TestContext.Current.CancellationToken;
        using var attempt = await http.PostAsJsonAsync("/documentos/1/titulo", new Rename("X"), ct);
        Assert.Equal(HttpStatusCode.BadRequest, attempt.StatusCode);
        using var scope = lab.Services.CreateScope();
        var stored = await scope.ServiceProvider.GetRequiredService<Registry>()
            .Papers.AsNoTracking().SingleAsync(p => p.Id == 1, ct);
        Assert.Equal("Ata da escola", stored.Title);
        Assert.Null(stored.Guest);
        Assert.Equal(0, stored.Revision);
    }
}
