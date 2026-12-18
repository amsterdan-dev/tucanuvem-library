using System.Collections.Concurrent;

static class Origens
{
    public static void Preparar(IServiceCollection servicos) =>
        servicos.AddCors(o => o.AddPolicy("quiosque", regra => regra
            .WithOrigins("http://feira:8081")
            .WithMethods("GET")
            .WithHeaders("X-Balcao")));

    public static void Ativar(WebApplication app)
    {
        var trilhas = new ConcurrentDictionary<Guid, ConcurrentQueue<string>>();
        app.UseWhen(ctx => ctx.Request.Path.StartsWithSegments("/externa"), ramo =>
        {
            ramo.Use(async (ctx, proximo) =>
            {
                if (Guid.TryParse(ctx.Request.Query["caso"], out var id))
                    trilhas.GetOrAdd(id, _ => new()).Enqueue(ctx.Request.Method);
                await proximo(ctx);
            });
            ramo.UseCors("quiosque");
        });
        app.MapGet("/externa", () => Results.Ok(new { titulo = "A terceira margem" }));
        app.MapDelete("/trilhas/{id:guid}", (Guid id) =>
            trilhas.TryRemove(id, out var pedidos) ? pedidos.ToArray() : []);
        app.MapGet("/quiosque", () => Results.Content("""
            <!doctype html><html lang="pt-BR"><meta charset="utf-8">
            <title>Quiosque</title><h1>Feira</h1><p id="saida">Carregando</p>
            <script>
            const p = new URLSearchParams(location.search)
            const headers = p.has("balcao") ? {"X-Balcao": "sul"} : {}
            const url = "http://feira:8080/externa?caso=" + encodeURIComponent(p.get("caso"))
            fetch(url, { headers }).then(r => r.json())
                .then(f => document.querySelector("#saida").textContent = f.titulo)
                .catch(() => document.querySelector("#saida").textContent = "Sem leitura")
            </script></html>
            """, "text/html"));
    }
}
