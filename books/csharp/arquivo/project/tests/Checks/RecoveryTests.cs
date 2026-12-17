using System.Net;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

public class RecoveryTests
{
    [Fact]
    public async Task TrocaSenhaRevogaSessaoAnteriorEInvalidaCodigo()
    {
        await using var lab = new Lab();
        using var old = lab.Browser();
        using var fresh = lab.Browser();
        var ana = await lab.Invite("ana");
        var ct = TestContext.Current.CancellationToken;
        using var login = await old.Post("/conta/entrar", ana);
        Assert.Equal(HttpStatusCode.NoContent, login.StatusCode);
        foreach (var name in new[] { "ninguem", "ana" })
        {
            using var response = await fresh.Post("/conta/recuperar", new Ask(name));
            Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
            Assert.Empty(await response.Content.ReadAsStringAsync(ct));
        }
        var mail = lab.Services.GetRequiredService<Mailbox>();
        var code = mail.Receive("ana@example.invalid");
        var updated = ana with { Password = Lab.Secret() };
        var reset = new Reset("ana", code, updated.Password);
        using var change = await fresh.Post("/conta/redefinir", reset);
        Assert.Equal(HttpStatusCode.NoContent, change.StatusCode);
        using var retry = await fresh.Post("/conta/redefinir", reset);
        Assert.Equal(HttpStatusCode.BadRequest, retry.StatusCode);
        using var expired = await old.GetAsync("/eu", ct);
        Assert.Equal(HttpStatusCode.Unauthorized, expired.StatusCode);
        using var previous = await fresh.Post("/conta/entrar", ana);
        Assert.Equal(HttpStatusCode.Unauthorized, previous.StatusCode);
        using var success = await fresh.Post("/conta/entrar", updated);
        Assert.Equal(HttpStatusCode.NoContent, success.StatusCode);
    }
}
