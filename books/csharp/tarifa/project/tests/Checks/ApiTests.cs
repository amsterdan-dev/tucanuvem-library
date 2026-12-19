using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Xunit;

public class ApiTests
{
    private static readonly DateTimeOffset Noon =
        new(2026, 12, 17, 15, 0, 0, TimeSpan.Zero);

    private static WebApplicationFactory<Program> Open() =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(host =>
            host.ConfigureServices(services =>
                services.AddSingleton<TimeProvider>(new FakeTimeProvider(Noon))));

    [Theory]
    [InlineData(null)]
    [InlineData(1)]
    [InlineData(-44641)]
    public async Task RecusaEntradaInvalida(int? minutes)
    {
        using var app = Open();
        using var client = app.CreateClient();
        object ticket = minutes is int value ? new { entry = Noon.AddMinutes(value) } : new { };
        using var response = await client.PostAsJsonAsync("/saidas", ticket, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Theory]
    [InlineData(101, true, 1200, "P|012,00")]
    [InlineData(101, false, 1600, "P|016,00")]
    [InlineData(1440, true, 2800, "P|028,00")]
    [InlineData(44640, false, 51200, "P|512,00")]
    [InlineData(44640, true, 50800, "P|508,00")]
    [InlineData(41, true, 650, "P|006,50")]
    [InlineData(10, true, 0, "L|ISENTO ")]
    [InlineData(41, false, 850, "P|008,50")]
    public async Task AceitaCortesia(int minutes, bool voucher, int expected, string expectedLine)
    {
        using var app = Open();
        using var client = app.CreateClient();
        var ticket = new { entry = Noon.AddMinutes(-minutes), voucher };
        using var response = await client.PostAsJsonAsync("/saidas", ticket, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        Assert.Equal(expected, body.GetProperty("cents").GetInt32());
        Assert.True(body.TryGetProperty("line", out var line), "Falta a linha do recibo");
        Assert.Equal(expectedLine, line.GetString());
    }

    [Fact]
    public async Task SaidaDepoisDeQuarentaEUmMinutos()
    {
        using var app = Open();
        using var client = app.CreateClient();
        var ticket = new { entry = Noon.AddMinutes(-41) };
        using var response = await client.PostAsJsonAsync("/saidas", ticket, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        Assert.Equal(850, body.GetProperty("cents").GetInt32());
    }
}
