using System.Net.Http.Json;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

public sealed class Lab : WebApplicationFactory<Program>
{
    private readonly string dir = Directory.CreateTempSubdirectory().FullName;
    public Microsoft.EntityFrameworkCore.Diagnostics.IInterceptor? Hook { get; init; }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("DataDir", dir);
        if (Hook is { } hook)
            builder.ConfigureServices(services =>
                services.ConfigureDbContext<Registry>(options => options.AddInterceptors(hook)));
    }

    public HttpClient Browser() => CreateClient(new()
    {
        BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false
    });

    public static string Secret() => Convert.ToHexString(RandomNumberGenerator.GetBytes(24)) + "aA8!";

    public async Task<Login> Invite(string id, bool confirm = true)
    {
        using var scope = Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<Member>>();
        var member = new Member { Id = id, UserName = id, Email = id + "@example.invalid" };
        var password = Secret();
        Assert.True((await users.CreateAsync(member, password)).Succeeded);
        if (confirm)
        {
            var code = await users.GenerateEmailConfirmationTokenAsync(member);
            Assert.True((await users.ConfirmEmailAsync(member, code)).Succeeded);
        }
        return new Login(id, password);
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        Directory.Delete(dir, true);
    }
}

public static class BrowserActions
{
    public static async Task<HttpResponseMessage> Post(this HttpClient http, string path, object body)
    {
        var ct = TestContext.Current.CancellationToken;
        var token = await http.GetFromJsonAsync<Dictionary<string, string>>("/csrf", ct);
        using var req = new HttpRequestMessage(HttpMethod.Post, path);
        req.Headers.Add("X-CSRF", token!["token"]);
        req.Content = JsonContent.Create(body);
        return await http.SendAsync(req, ct);
    }
}
