var builder = WebApplication.CreateBuilder(args);
builder.Services.ConfigureHttpJsonOptions(o => o.SerializerOptions.AllowDuplicateProperties = false);
var app = builder.Build();

var envios = new Dictionary<Guid, Historico>();
var trava = new object();

app.MapGet("/pronto", () => Results.Ok("avisos"));
app.MapGet("/historico/{id:guid}", (Guid id) =>
{
    lock (trava)
        return envios.TryGetValue(id, out var h) ? Results.Ok(h) : Results.NotFound();
});

app.MapPost("/envios/{id:guid}", (Guid id, Pedido pedido, HttpRequest req) =>
{
    if (id == Guid.Empty || string.IsNullOrWhiteSpace(pedido.Texto))
        return Results.BadRequest();
    var seguro = req.Headers.TryGetValue("Idempotency-Key", out var chave);
    if (seguro && (chave.Count != 1 || chave[0] != id.ToString())) return Results.BadRequest();

    lock (trava)
    {
        if (!envios.TryGetValue(id, out var anterior))
            anterior = new Historico(pedido.Texto, seguro, 0, 0);
        if (anterior.Texto != pedido.Texto || anterior.ComChave != seguro)
            return Results.Conflict();

        var atual = anterior with
        {
            Tentativas = anterior.Tentativas + 1,
            Efeitos = seguro ? 1 : anterior.Efeitos + 1
        };
        envios[id] = atual;
        return Results.Ok(atual);
    }
});

app.Run();

public sealed record Pedido(string Texto);
public sealed record Historico(string Texto, bool ComChave, int Tentativas, int Efeitos);
public partial class Program;
