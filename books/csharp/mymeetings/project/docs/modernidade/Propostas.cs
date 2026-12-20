#:sdk Microsoft.NET.Sdk.Web
#:property PublishAot=false
using System.Net;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Mvc;

var builder = WebApplication.CreateBuilder(args);
builder.Logging.ClearProviders();
builder.Services.AddScoped<IPropostas, Lista>();
builder.Services.AddControllers();
await using var app = builder.Build();
app.Urls.Clear();
app.Urls.Add("http://127.0.0.1:0");
app.MapControllers();
var grupo = app.MapGroup("/nova/api/meetings");
grupo.MapGet("/meetingGroupProposals", async (IPropostas modulo, CancellationToken ct) =>
{
    var dados = await modulo.Ler(ct);
    return TypedResults.Ok(dados);
});
await app.StartAsync();
using var cliente = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
var esperado = JsonNode.Parse("""[{"id":7,"name":"Leitura","statusCode":"Waiting"}]""");
foreach (string prefixo in new[] { "/mvc", "/nova" })
{
    using var resposta = await cliente.GetAsync(prefixo + "/api/meetings/meetingGroupProposals");
    var corpo = await resposta.Content.ReadFromJsonAsync<JsonNode>();
    if (resposta.StatusCode != HttpStatusCode.OK ||
        resposta.Content.Headers.ContentType?.MediaType != "application/json" ||
        !JsonNode.DeepEquals(corpo, esperado))
        throw new InvalidOperationException("Quebra de contrato em " + prefixo);
    Console.WriteLine($"{prefixo} 200, uma proposta conferida");
}

public record Proposta(int Id, string Name, string StatusCode);
public interface IPropostas { Task<Proposta[]> Ler(CancellationToken ct); }
public sealed class Lista : IPropostas
{
    public Task<Proposta[]> Ler(CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        return Task.FromResult<Proposta[]>([new(7, "Leitura", "Waiting")]);
    }
}
[ApiController]
[Route("mvc/api/meetings/meetingGroupProposals")]
public sealed class ListaController(IPropostas modulo) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<Proposta[]>> Get(CancellationToken ct)
        => Ok(await modulo.Ler(ct));
}
