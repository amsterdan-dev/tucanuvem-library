using System.Net;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using OtpNet;
using Xunit;

public class FactorTests
{
    [Fact]
    public async Task SenhaSozinhaDeixaAEntradaPendente()
    {
        await using var lab = new Lab();
        var ana = await lab.Invite("ana");
        using var scope = lab.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<Member>>();
        var member = (await users.FindByIdAsync("ana"))!;
        Assert.True((await users.ResetAuthenticatorKeyAsync(member)).Succeeded);
        var key = (await users.GetAuthenticatorKeyAsync(member))!;
        var app = new Totp(Base32Encoding.ToBytes(key));
        Assert.True(await users.VerifyTwoFactorTokenAsync(member,
            TokenOptions.DefaultAuthenticatorProvider, app.ComputeTotp()));
        Assert.True((await users.SetTwoFactorEnabledAsync(member, true)).Succeeded);

        using var browser = lab.Browser();
        using var first = await browser.Post("/conta/entrar", ana);
        Assert.Equal(HttpStatusCode.Accepted, first.StatusCode);
        var ct = TestContext.Current.CancellationToken;
        using var pending = await browser.GetAsync("/eu", ct);
        Assert.Equal(HttpStatusCode.Unauthorized, pending.StatusCode);
        using var invalid = await browser.Post("/conta/fator", new Factor("invalido"));
        Assert.Equal(HttpStatusCode.Unauthorized, invalid.StatusCode);
        using var second = await browser.Post("/conta/fator", new Factor(app.ComputeTotp()));
        Assert.Equal(HttpStatusCode.NoContent, second.StatusCode);
        using var allowed = await browser.GetAsync("/eu", ct);
        Assert.Equal(HttpStatusCode.OK, allowed.StatusCode);
    }
}
