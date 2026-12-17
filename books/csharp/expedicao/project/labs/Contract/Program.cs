using System.Net;
using System.Net.Http.Json;
using PactNet;
using PactNet.Verifier;

var server = new Uri(args[0]);
var dir = args[1];
var order = new { shipment = "11111111-1111-4111-8111-111111111111", grams = 501 };
var pact = Pact.V4("Balcao", "Expedicao", new PactConfig { PactDir = dir })
    .WithHttpInteractions();
pact.UponReceiving("a primeira remessa do balcao")
    .WithRequest(HttpMethod.Post, "/etiquetas")
    .WithJsonBody(order)
    .WillRespond()
    .WithStatus(HttpStatusCode.OK)
    .WithJsonBody(new { order.shipment, order.grams, number = 1 });

await pact.VerifyAsync(async context =>
{
    using var http = new HttpClient { BaseAddress = context.MockServerUri };
    var receipt = await Counter.Print(http, order.shipment, order.grams);
    if (receipt != "#1 · 501 g") throw new Exception(receipt);
});

using var verifier = new PactVerifier("Expedicao", new PactVerifierConfig());
verifier.WithHttpEndpoint(server)
    .WithFileSource(new FileInfo(Path.Combine(dir, "Balcao-Expedicao.json")))
    .Verify();

record Receipt(string Shipment, int Grams, int Number);

static class Counter
{
    public static async Task<string> Print(HttpClient http, string shipment, int grams)
    {
        using var response = await http.PostAsJsonAsync("/etiquetas", new { shipment, grams });
        response.EnsureSuccessStatusCode();
        var label = await response.Content.ReadFromJsonAsync<Receipt>();
        if (label?.Shipment != shipment || label.Grams != grams || label.Number <= 0)
            throw new Exception("Etiqueta incompatível");
        return $"#{label.Number} · {label.Grams} g";
    }
}
