static partial class Acervo
{
    static object Publicas(object pedido) => new { @bool = new {
        must = pedido, filter = new { term = new { publico = true } }
    } };
    public static async Task Aula07(bool erro, string[] args)
    {
        await Semear("facetas");
        var pedido = Pedido("praca");
        var doc = await Enviar("POST", "facetas/_search?allow_partial_search_results=false", new {
            query = erro ? pedido : Publicas(pedido),
            post_filter = new { term = new { publico = true } },
            aggs = new { tipos = new { terms = new { field = "tipo" } } }
        });
        var lista = doc["hits"]!["hits"]!.AsArray();
        var tipos = doc["aggregations"]!["tipos"]!["buckets"]!.AsArray();
        Console.WriteLine($"linhas={lista.Count} tipos={tipos.ToJsonString()}");
        Exigir(!(bool)doc["timed_out"]! && lista.Select(Id).Order().SequenceEqual(["F-01","F-02"])
            && tipos.Count == 1 && (string)tipos[0]!["key"]! == "foto"
            && (int)tipos[0]!["doc_count"]! == 2, "proteger a contagem também");
    }
}
