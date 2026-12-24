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

    static bool FechamentoCorreto(JsonElement dado, string versao)
    {
        if (dado.ValueKind != JsonValueKind.Object || !dado.TryGetProperty("id", out var id) ||
            id.ValueKind != JsonValueKind.Number || !id.TryGetInt32(out int caixa) || caixa != 7)
            return false;
        if (versao == "v1")
            return dado.TryGetProperty("totalCentavos", out var total) &&
                total.ValueKind == JsonValueKind.Number && total.TryGetInt32(out int valor) && valor == 790;
        return dado.TryGetProperty("valor", out var dinheiro) && dinheiro.ValueKind == JsonValueKind.Object &&
            dinheiro.TryGetProperty("moeda", out var moeda) && moeda.ValueKind == JsonValueKind.String &&
            moeda.GetString() == "BRL" && dinheiro.TryGetProperty("unidadesMenores", out var unidades) &&
            unidades.ValueKind == JsonValueKind.String && unidades.GetString()!.TrimStart('0') == "790";
    }

    public static async Task Aula15(bool erro, string[] args)
    {
        // O padrão do contrato v2 também permite zeros à esquerda.
        using var zeros = JsonDocument.Parse("""
            {"id":7,"valor":{"moeda":"BRL","unidadesMenores":"0790"}}
            """);
        if (!FechamentoCorreto(zeros.RootElement, "v2") || FechamentoCorreto(zeros.RootElement, "v1"))
            throw new Exception("compatibilidade do exemplo");
        bool abrir = args.Contains("portal");
        await using var app = Servidor(abrir);
        Portal(app, erro);
        if (abrir) { await app.RunAsync(); return; }
        using var http = await Cliente(app);
        string pagina = await http.GetStringAsync("/");
        foreach (string versao in new[] { "v1", "v2" })
        {
            string link = $"/contratos/{versao}.json";
            if (!pagina.Contains($"href=\"{link}\"")) throw new Exception("link");
            var doc = await http.GetFromJsonAsync<JsonElement>(link);
            var rota = doc.GetProperty("paths").EnumerateObject().Single();
            if (!rota.Value.TryGetProperty("get", out var consulta) || consulta.ValueKind != JsonValueKind.Object)
                throw new Exception($"{versao} sem consulta GET");
            var modelo = rota.Name;
            if (!System.Text.RegularExpressions.Regex.IsMatch(modelo, @"^/v[0-9]+/relatorios/\{id\}$"))
                throw new Exception("rota sem o modelo de caixa");
            using var r = await http.GetAsync(modelo.Replace("{id}", "7"));
            Console.WriteLine($"{versao}={(int)r.StatusCode}");
            Exigir(r.StatusCode == HttpStatusCode.OK &&
                   r.Content.Headers.ContentType?.MediaType == "application/json" &&
                   FechamentoCorreto(await r.Content.ReadFromJsonAsync<JsonElement>(), versao),
                   "exemplo fora de data");
            using var outro = await http.GetAsync(modelo.Replace("{id}", "8"));
            if (outro.StatusCode != HttpStatusCode.NotFound)
                throw new Exception("caixa ausente no portal");
        }
    }
}
