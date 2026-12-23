using System.Collections.Concurrent;
using System.Text.Json.Serialization;

static class Interesses
{
    public static void Mapear(WebApplication app)
    {
        var listas = new ConcurrentDictionary<Guid, ConcurrentDictionary<Guid, Escolha>>();
        var raiz = app.MapGroup("/listas/{lista:guid}");
        ConcurrentDictionary<Guid, Escolha> Itens(Guid lista) => listas.GetOrAdd(lista, _ => new());

        raiz.MapPost("/", (Guid lista, Escolha pedido) =>
        {
            if (pedido.Livro != 42) return Results.BadRequest();
            var chave = Guid.NewGuid();
            Itens(lista)[chave] = pedido;
            return Results.Created($"/listas/{lista}/{chave}", new { chave });
        });
        raiz.MapGet("/", (Guid lista) =>
            listas.TryGetValue(lista, out var itens) ? itens.Count : 0);
        const string item = "/{chave:guid}";
        raiz.MapMethods(item, ["GET", "HEAD"], (Guid lista, Guid chave) =>
            listas.TryGetValue(lista, out var itens) && itens.TryGetValue(chave, out var escolha)
                ? Results.Ok(escolha) : Results.NotFound());
        raiz.MapPut(item, (Guid lista, Guid chave, Escolha pedido) =>
        {
            if (pedido.Livro != 42) return Results.BadRequest();
            var itens = Itens(lista);
            while (true)
            {
                if (itens.TryAdd(chave, pedido))
                    return Results.Created($"/listas/{lista}/{chave}", pedido);
                if (itens.TryGetValue(chave, out var atual) &&
                    itens.TryUpdate(chave, pedido, atual))
                    return Results.NoContent();
            }
        });
        raiz.MapPatch(item, (Guid lista, Guid chave, Aviso ajuste) =>
        {
            if (!listas.TryGetValue(lista, out var itens) || !itens.TryGetValue(chave, out var antes))
                return Results.NotFound();
            return itens.TryUpdate(chave, antes with { Avisar = ajuste.Avisar }, antes)
                ? Results.NoContent() : Results.Conflict();
        });
        raiz.MapDelete(item, (Guid lista, Guid chave) =>
            listas.TryGetValue(lista, out var itens) && itens.TryRemove(chave, out _)
                ? Results.NoContent() : Results.NotFound());
        raiz.MapMethods(item, ["OPTIONS"], (HttpResponse resposta) =>
        {
            resposta.Headers.Allow = "GET, HEAD, PUT, PATCH, DELETE, OPTIONS";
            return Results.NoContent();
        });
    }
    public record Escolha(int Livro, [property: JsonRequired] bool Avisar);
    public record Aviso([property: JsonRequired] bool Avisar);
}
