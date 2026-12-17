using System.Net;
using System.Net.Http.Json;
using Xunit;

public class SessionTests
{
    [Fact]
    public async Task EntradaESaida()
    {
        await using var lab = new Lab();
        var user = await lab.Invite("ana");
        using var http = lab.Browser();
        var ct = TestContext.Current.CancellationToken;
        using var start = await http.Post("/conta/entrar", user);
        Assert.Equal(HttpStatusCode.NoContent, start.StatusCode);
        var cookie = start.Headers.GetValues("Set-Cookie").Single(
            s => s.StartsWith("__Host-Arquivo="));
        foreach (var flag in new[] { "secure", "httponly", "samesite=strict" })
            Assert.True(cookie.Contains(flag, StringComparison.OrdinalIgnoreCase));
        using var before = await http.GetAsync("/eu", ct);
        Assert.Equal(HttpStatusCode.OK, before.StatusCode);
        using var end = await http.Post("/conta/sair", new {});
        Assert.Equal(HttpStatusCode.NoContent, end.StatusCode);
        using var after = await http.GetAsync("/eu", ct);
        Assert.Equal(HttpStatusCode.Unauthorized, after.StatusCode);
    }

    [Fact]
    public async Task ExigeConfirmacaoESinalDoCliente()
    {
        await using var lab = new Lab();
        var pending = await lab.Invite("ana", false);
        using var http = lab.Browser();
        using var missing = await http.PostAsJsonAsync("/conta/entrar", pending,
            TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.BadRequest, missing.StatusCode);
        using var denied = await http.Post("/conta/entrar", pending);
        Assert.Equal(HttpStatusCode.Unauthorized, denied.StatusCode);
    }
}
