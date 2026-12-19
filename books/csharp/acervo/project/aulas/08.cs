static partial class Acervo
{
    public static async Task Aula08(bool erro, string[] args)
    {
        await Semear("paginas");
        var aberto = await Enviar("POST", "paginas/_search/point_in_time?keep_alive=1m");
        var id = (string)aberto["pit_id"]!;
        async Task<JsonArray> Pagina(JsonNode? cursor)
        {
            var corpo = new JsonObject {
                ["query"] = JsonSerializer.SerializeToNode(Publicas(new { match_all = new { } })),
                ["size"] = 2, ["sort"] = new JsonArray("codigo")
            };
            if (!erro) corpo["pit"] = new JsonObject { ["id"] = id, ["keep_alive"] = "1m" };
            if (cursor != null)
            {
                if (erro) corpo["from"] = 2;
                else corpo["search_after"] = cursor.DeepClone();
            }
            var doc = await Enviar("POST", (erro ? "paginas/" : "") +
                "_search?allow_partial_search_results=false", corpo);
            id = (string?)doc["pit_id"] ?? id;
            Exigir(!(bool)doc["timed_out"]!, "tempo de página");
            return doc["hits"]!["hits"]!.AsArray();
        }
        try
        {
            var a = await Pagina(null);
            await Enviar("PUT", "paginas/_doc/A-00?refresh=true", new Ficha("A-00", "Porto", "Rio"));
            var b = await Pagina(a.Last()!["sort"]);
            var trilha = a.Concat(b).Select(Id).ToArray();
            Console.WriteLine(string.Join(", ", trilha));
            Exigir(trilha.SequenceEqual(["F-01", "F-02", "M-03"]),
                "visitar cada ficha do recorte uma vez");
        }
        finally
        {
            await Enviar("DELETE", "_search/point_in_time", new { pit_id = new[] { id } });
        }
    }
}
