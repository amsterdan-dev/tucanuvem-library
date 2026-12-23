using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Tarifa;
using Xunit;

public class EdgeTests
{
    [Fact]
    public void DuracaoSemDataCabeEmUmDia()
    {
        var day = TimeSpan.FromDays(1);
        Assert.Equal(1600, Meter.Price(day));
        Assert.Throws<ArgumentOutOfRangeException>(() => Meter.Price(day.Add(TimeSpan.FromTicks(1))));
        Assert.Throws<ArgumentOutOfRangeException>(() => Meter.Quote(TimeSpan.MaxValue));
    }

    private static readonly DateTimeOffset Noon =
        new(2026, 12, 17, 15, 0, 0, TimeSpan.Zero);

    private static async Task Check(DateTimeOffset exit, string entry,
        int? cents, string? line, bool voucher = false)
    {
        var ct = TestContext.Current.CancellationToken;
        using var host = new WebApplicationFactory<Program>();
        using var app = host.WithWebHostBuilder(builder =>
            builder.ConfigureServices(services =>
                services.AddSingleton<TimeProvider>(new FakeTimeProvider(exit))));
        using var client = app.CreateClient();
        using var response = await client.PostAsJsonAsync("/saidas", new { entry, voucher }, ct);
        if (cents is null)
        {
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
            return;
        }
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>(ct);
        Assert.Equal(cents.Value, body.GetProperty("cents").GetInt32());
        Assert.Equal(line, body.GetProperty("line").GetString());
    }

    [Theory]
    [InlineData("2026-12-17T14:50:00.Z", null, null)]
    [InlineData("2026-12-17T14:50:00+0000", null, null)]
    [InlineData("2026-12-17T14:50:00+0:00", null, null)]
    [InlineData("2026-12-17T14:50:00.00000000Z", null, null)]
    [InlineData("2026-12-17T14:50:00.0Z", 0, "L|ISENTO ")]
    [InlineData("2026-12-17T11:49:59.9-03:00", 600, "P|006,00")]
    public Task FormatoDoBilhete(string entry, int? cents, string? line) =>
        Check(Noon, entry, cents, line);

    [Fact]
    public Task ExigeDeslocamento() =>
        Check(Noon, "2026-12-17T00:00:00", null, null);

    [Theory]
    [InlineData("2026-12-17T14:50:00Z", 0, "L|ISENTO ")]
    [InlineData("2026-12-17T14:49:59.9999999Z", 600, "P|006,00")]
    [InlineData("2026-12-17T15:00:00.0000001Z", null, null)]
    [InlineData("2026-11-16T15:00:00Z", 51200, "P|512,00")]
    [InlineData("2026-11-16T14:59:59.9999999Z", null, null)]
    public Task PreservaOTick(string entry, int? cents, string? line) =>
        Check(Noon, entry, cents, line);

    [Theory]
    [InlineData("2026-12-18T02:45:00Z")]
    [InlineData("2026-12-17T23:45:00-03:00")]
    public Task MesmaEntrada(string entry) =>
        Check(new(2026, 12, 18, 3, 0, 1, TimeSpan.Zero), entry, 1200, "P|012,00");

    [Theory]
    [InlineData(0, "2026-12-16T15:00:00Z", 2800, "P|028,00")]
    [InlineData(1, "2026-12-16T15:00:01Z", 3400, "P|034,00")]
    public Task TrintaESeisHoras(int second, string entry, int cents, string line) =>
        Check(new(2026, 12, 18, 3, 0, second, TimeSpan.Zero), entry, cents, line, true);
}
