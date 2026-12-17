using System.Net;
using Xunit;

public class SchemeTests
{
    [Fact]
    public async Task CookieDaMesaNaoAbreAPIExterna()
    {
        await using var lab = new Lab();
        using var http = lab.Browser();
        var ct = TestContext.Current.CancellationToken;
        using var login = await http.Post("/conta/entrar", await lab.Invite("ana"));
        Assert.Equal(HttpStatusCode.NoContent, login.StatusCode);
        using var local = await http.GetAsync("/documentos/1", ct);
        Assert.Equal(HttpStatusCode.OK, local.StatusCode);
        using var api = await http.GetAsync("/api/documentos/1", ct);
        Assert.Equal(HttpStatusCode.Unauthorized, api.StatusCode);
        Assert.Contains(api.Headers.WwwAuthenticate, h => h.Scheme == "Bearer");
    }
}
