using System.Net;
using System.Net.Http.Json;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Shipping;
using Xunit;

public class HttpTests
{
    [Fact]
    public async Task DuasRequisicoesPreservamUmaEtiqueta()
    {
        var depot = new Depot();
        await using var factory = new WebApplicationFactory<Desk>();
        await using var server = factory.WithWebHostBuilder(b =>
            b.ConfigureTestServices(s => s.AddSingleton<ICarrier>(depot)));
        using var http = server.CreateClient();
        var ct = TestContext.Current.CancellationToken;
        var parcel = new Parcel(Guid.NewGuid(), 500);

        using var first = await http.PostAsJsonAsync("/etiquetas", parcel, ct);
        using var again = await http.PostAsJsonAsync("/etiquetas", parcel, ct);
        using var other = await http.PostAsJsonAsync("/etiquetas", parcel with { Grams = 501 }, ct);

        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal(HttpStatusCode.OK, again.StatusCode);
        var expected = new Label(parcel.Shipment, 500, 1);
        Assert.Equal(expected, await first.Content.ReadFromJsonAsync<Label>(ct));
        Assert.Equal(expected, await again.Content.ReadFromJsonAsync<Label>(ct));
        Assert.Equal(HttpStatusCode.Conflict, other.StatusCode);
        Assert.Equal("application/problem+json", other.Content.Headers.ContentType?.MediaType);
        var problem = await other.Content.ReadFromJsonAsync<ProblemDetails>(ct);
        Assert.Equal(409, problem?.Status);
        Assert.Equal(1, depot.Count);
    }

    [Theory]
    [InlineData("{\"shipment\":\"00000000-0000-0000-0000-000000000000\",\"grams\":500}", 400)]
    [InlineData("{", 400)]
    [InlineData("{\"shipment\":\"11111111-1111-4111-8111-111111111111\",\"grams\":30001}", 400)]
    public async Task RecusaSemEmitir(string json, int status)
    {
        var depot = new Depot();
        await using var factory = new WebApplicationFactory<Desk>();
        await using var server = factory.WithWebHostBuilder(b =>
            b.ConfigureTestServices(s => s.AddSingleton<ICarrier>(depot)));
        using var http = server.CreateClient();
        using var body = new StringContent(json, Encoding.UTF8, "application/json");

        using var response = await http.PostAsync("/etiquetas", body,
            TestContext.Current.CancellationToken);

        Assert.Equal(status, (int)response.StatusCode);
        Assert.Equal(0, depot.Count);
    }

    [Fact]
    public async Task EnderecoDaCotacaoRespeitaOInstanteDeExpiracao()
    {
        var clock = new FakeTimeProvider();
        await using var factory = new WebApplicationFactory<Desk>();
        await using var server = factory.WithWebHostBuilder(b =>
            b.ConfigureTestServices(s => s.AddSingleton<TimeProvider>(clock)));
        using var http = server.CreateClient();
        var ct = TestContext.Current.CancellationToken;

        using var created = await http.PostAsync("/cotacoes/501", null, ct);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var quote = await created.Content.ReadFromJsonAsync<Quote>(ct);
        Assert.NotNull(quote);
        Assert.Equal(1440, quote.Cents);
        var location = created.Headers.Location;
        Assert.Equal($"/cotacoes/{quote.Id}", location?.OriginalString);
        Assert.Equal(quote, await http.GetFromJsonAsync<Quote>(location, ct));

        clock.Advance(TimeSpan.FromMinutes(10));
        using var expired = await http.GetAsync(location, ct);
        Assert.Equal(HttpStatusCode.NotFound, expired.StatusCode);
    }
}
