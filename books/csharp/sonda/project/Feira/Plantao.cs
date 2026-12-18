using System.Collections.Concurrent;

static class Plantao
{
    private record Painel(int Livro, bool Atalho, int Porta);

    public static void Mapear(WebApplication app)
    {
        var ativos = new ConcurrentDictionary<Guid, Painel>();
        string[] causas = ["livro", "rota", "porta"];
        app.MapPost("/turnos", (string? caso) =>
        {
            caso ??= causas[Random.Shared.Next(causas.Length)];
            if (!causas.Contains(caso)) return Results.BadRequest();
            var id = Guid.NewGuid();
            ativos[id] = new(caso == "livro" ? 43 : 42, caso == "rota",
                caso == "porta" ? 8082 : 8080);
            return Results.Created($"/turnos/{id}", new { id });
        });

        app.MapGet("/turnos/{id:guid}", (Guid id) =>
        {
            if (!ativos.TryGetValue(id, out var p)) return Results.NotFound();
            string caminho = p.Atalho ? "/atalho" : $"/api/livros/{p.Livro}";
            string url = $"http://feira:{p.Porta}{caminho}";
            return Results.Content($$"""
                <!doctype html><html lang="pt-BR"><meta charset="utf-8">
                <title>Plantão</title><h1>Feira de livros</h1>
                <p id="estado">Buscando</p>
                <script>
                const estado = document.querySelector("#estado")
                fetch("{{url}}").then(async r => {
                    if (!r.ok) throw Error()
                    const livro = await r.json()
                    if (livro.id !== 42) throw Error()
                    estado.textContent = livro.titulo
                }).catch(() => estado.textContent = "Sem ficha")
                </script></html>
                """, "text/html");
        });

        app.MapPut("/turnos/{id:guid}/{campo}", (Guid id, string campo) =>
        {
            if (!ativos.TryGetValue(id, out var p)) return Results.NotFound();
            var outro = campo switch
            {
                "livro" => p with { Livro = 42 },
                "rota" => p with { Atalho = false },
                "porta" => p with { Porta = 8080 },
                _ => null
            };
            if (outro == null) return Results.BadRequest();
            return ativos.TryUpdate(id, outro, p) ? Results.NoContent() : Results.Conflict();
        });
        app.MapDelete("/turnos/{id:guid}", (Guid id) =>
            ativos.TryRemove(id, out _) ? Results.NoContent() : Results.NotFound());
    }
}
