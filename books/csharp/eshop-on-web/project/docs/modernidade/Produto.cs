#:sdk Microsoft.NET.Sdk.Web
#:property PublishAot=false
using System.Net;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Http.Metadata;

var builder = WebApplication.CreateSlimBuilder(args);
builder.Logging.ClearProviders();
await using var app = builder.Build();
app.Urls.Clear();
app.Urls.Add("http://127.0.0.1:0");
var catalogo = app.MapGroup("/api/catalog");
catalogo.MapGet("/{id:int}", Buscar).WithName("getProduct").ProducesProblem(404);
await app.StartAsync();
var rota = ((IEndpointRouteBuilder)app).DataSources.SelectMany(s => s.Endpoints)
    .Single(e => e.Metadata.GetMetadata<IEndpointNameMetadata>()?.EndpointName == "getProduct");
var codigos = rota.Metadata.GetOrderedMetadata<IProducesResponseTypeMetadata>()
    .Select(t => t.StatusCode).ToHashSet();
if (!codigos.SetEquals([200, 404]))
    throw new InvalidOperationException("Falta declarar o resultado do catálogo");

using var cliente = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
foreach (int id in new[] { 7, 8 })
{
    using var r = await cliente.GetAsync($"/api/catalog/{id}");
    var tipo = r.Content.Headers.ContentType?.MediaType;
    var json = await r.Content.ReadFromJsonAsync<JsonNode>();
    if (id == 7)
    {
        if (r.StatusCode != HttpStatusCode.OK || tipo != "application/json" ||
            !JsonNode.DeepEquals(json, JsonNode.Parse("""{"id":7,"name":"Xícara"}""")))
            throw new InvalidOperationException("Produto incompatível");
    }
    else if (r.StatusCode != HttpStatusCode.NotFound || tipo != "application/problem+json" ||
             json?["status"]?.GetValue<int>() != 404)
        throw new InvalidOperationException("Ausência incompatível");
    Console.WriteLine($"{id} {(int)r.StatusCode} {tipo}");
}
static Results<Ok<Produto>, ProblemHttpResult> Buscar(int id)
{
    if (id == 7) return TypedResults.Ok(new Produto(7, "Xícara"));
    return TypedResults.Problem(statusCode: 404, title: "Produto não encontrado");
}
public record Produto(int Id, string Name);
