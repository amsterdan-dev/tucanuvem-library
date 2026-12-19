static partial class Conector
{
    static void Portal(WebApplication app, bool antigo)
    {
        Anunciar(app);
        VersaoUm(app);
        VersaoDois(app, Diario.Where(v => v.Confirmada).Sum(v => (long)v.Centavos));
        app.MapGet("/", () => Results.Content(Arquivo("portal.html"), "text/html; charset=utf-8"));
        app.MapGet("/contratos/{versao}.json", (string versao) =>
        {
            if (versao is not ("v1" or "v2")) return Results.NotFound();
            string doc = Arquivo($"contratos/{versao}.json");
            if (antigo) doc = doc.Replace("/v1/relatorios", "/v0/relatorios");
            return Results.Content(doc, "application/json");
        });
    }

    public static async Task Aula15(bool erro, string[] args)
    {
        bool abrir = args.Contains("portal");
        await using var app = Servidor(abrir);
        Portal(app, erro);
        if (abrir) { await app.RunAsync(); return; }
        using var http = await Cliente(app);
        string pagina = await http.GetStringAsync("/");
        foreach (string versao in new[] { "v1", "v2" })
        {
            string link = $"/contratos/{versao}.json";
            if (!pagina.Contains(link)) throw new Exception("link");
            var doc = await http.GetFromJsonAsync<JsonElement>(link);
            var modelo = doc.GetProperty("paths").EnumerateObject().Single().Name;
            using var r = await http.GetAsync(modelo.Replace("{id}", "7"));
            Console.WriteLine($"{versao}={(int)r.StatusCode}");
            Exigir(r.IsSuccessStatusCode && (await r.Content.ReadAsStringAsync()).Contains("790"),
                   "exemplo fora de data");
        }
    }
}
