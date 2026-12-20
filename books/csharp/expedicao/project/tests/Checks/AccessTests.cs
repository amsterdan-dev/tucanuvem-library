using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Shipping;
using Xunit;

public class AccessTests
{
    [Theory]
    [InlineData(null, 1, 401, 401)]
    [InlineData("bia", 1, 200, 204)]
    [InlineData("bia", 2, 404, 404)]
    [InlineData("caio", 1, 404, 404)]
    [InlineData("caio", 2, 200, 204)]
    [InlineData("bia", 99, 404, 404)]
    [InlineData("corrompido", 1, 401, 401)]
    public async Task ConferenciaPrivada(string? name, int id, int read, int write)
    {
        await using var server = new WebApplicationFactory<Desk>();
        using var http = server.CreateClient(new()
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = false,
            HandleCookies = false
        });
        var log = server.Services.GetRequiredService<ChecksLog>();
        if (name != null)
        {
            var options = server.Services.GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>()
                .Get("DeskCookie");
            var identity = new ClaimsIdentity([new Claim(ClaimTypes.Name, name)], "DeskCookie");
            var ticket = new AuthenticationTicket(new ClaimsPrincipal(identity), "DeskCookie");
            var value = name == "corrompido" ? "invalid" : options.TicketDataFormat.Protect(ticket);
            http.DefaultRequestHeaders.Add("Cookie", $"exp.operator={value}");
        }
        var path = $"/conferencias/{id}";
        var ct = TestContext.Current.CancellationToken;
        using var view = await http.GetAsync(path, ct);
        var body = await view.Content.ReadAsStringAsync(ct);
        Assert.Equal(read, (int)view.StatusCode);
        Uri? destino = read == 401
            ? new Uri("https://localhost/Account/Login?ReturnUrl=" + Uri.EscapeDataString(path))
            : null;
        Assert.Equal(destino, view.Headers.Location);
        Assert.Empty(log.Confirmed);
        if (read == 200)
        {
            var json = System.Text.Json.Nodes.JsonNode.Parse(body)!.AsObject();
            Assert.Single(json);
            Assert.Equal(log.Items[id].Note, json["note"]!.GetValue<string>());
        }
        else
        {
            var error = System.Text.Json.Nodes.JsonNode.Parse(body)!.AsObject();
            Assert.False(error.ContainsKey("note"));
            foreach (var review in log.Items.Values)
                Assert.DoesNotContain(review.Note, error.ToJsonString(
                    new() { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping }));
        }

        if (read == 200)
        {
            using var missing = await http.PutAsync(path, null, ct);
            Assert.Equal(400, (int)missing.StatusCode);
            Assert.Empty(log.Confirmed);

            using var refusal = new HttpRequestMessage(HttpMethod.Put, path);
            refusal.Headers.Add("X-Confirm", "no");
            using var refused = await http.SendAsync(refusal, ct);
            Assert.Equal(400, (int)refused.StatusCode);
            Assert.Empty(log.Confirmed);
        }

        http.DefaultRequestHeaders.Add("X-Confirm", "yes");
        using var result = await http.PutAsync(path, null, ct);
        Assert.Equal(write, (int)result.StatusCode);
        Assert.Equal(destino, result.Headers.Location);
        if (write == 204)
        {
            var entry = Assert.Single(log.Confirmed);
            Assert.Equal(id, entry.Key);
            Assert.Equal(name, entry.Value);
        }
        else Assert.Empty(log.Confirmed);
    }
}
