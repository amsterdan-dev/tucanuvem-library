static partial class Acervo
{
    static readonly HttpClient motor = new() { BaseAddress = new Uri("http://busca:9200/") };
    static async Task<JsonNode> Enviar(string verbo, string rota, object? corpo = null,
        int? tolerar = null)
    {
        using var req = new HttpRequestMessage(new HttpMethod(verbo), rota);
        if (corpo is string linhas)
            req.Content = new StringContent(linhas, Encoding.UTF8, "application/x-ndjson");
        else if (corpo != null) req.Content = JsonContent.Create(corpo);
        using var res = await motor.SendAsync(req);
        var doc = JsonNode.Parse(await res.Content.ReadAsStringAsync())!;
        if ((int)res.StatusCode != tolerar) res.EnsureSuccessStatusCode();
        return doc;
    }
    static async Task Novo(string nome, object? modelo = null)
    {
        await Enviar("DELETE", nome, tolerar: 404);
        await Enviar("PUT", nome, modelo ?? new { settings = new {
            number_of_shards = 1, number_of_replicas = 0, refresh_interval = "-1" } });
    }
    static async Task<JsonArray> Buscar(string nome, object corpo)
    {
        var dados = await Enviar("POST", nome + "/_search?allow_partial_search_results=false", corpo);
        Exigir(!dados["timed_out"]!.GetValue<bool>(), "tempo de busca");
        return dados["hits"]!["hits"]!.AsArray();
    }
    public static async Task Aula02(bool erro, string[] args)
    {
        await Novo("vista");
        await Enviar("PUT", "vista/_doc/7", new { titulo = "Praça" });
        var original = await Enviar("GET", "vista/_doc/7");
        int antes = (await Buscar("vista", new { })).Count;
        if (!erro) await Enviar("POST", "vista/_refresh");
        int depois = (await Buscar("vista", new { })).Count;
        Console.WriteLine($"por id={original["found"]} pesquisa={antes}->{depois}");
        if (!(bool)original["found"]! || antes != 0 || (erro && depois != 0))
            throw new Exception("controle da vista inicial");
        Exigir(depois == 1, "atualizar a vista");
    }
}
