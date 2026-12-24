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
        if ((bool)doc["timed_out"]!) throw new InvalidDataException("busca incompleta");
        var lista = doc["hits"]!["hits"]!.AsArray();
        var tipos = doc["aggregations"]!["tipos"]!["buckets"]!.AsArray();
        Console.WriteLine($"linhas={lista.Count} tipos={tipos.ToJsonString()}");
        bool Contem(string tipo, int quantidade) => tipos.Any(t =>
            (string)t!["key"]! == tipo && (int)t["doc_count"]! == quantidade);
        if (!lista.Select(Id).Order().SequenceEqual(["F-01","F-02"]) || !Contem("foto", 2))
            throw new Exception("controle das fotos públicas");
        if (erro && (tipos.Count != 2 || !Contem("carta", 1)))
            throw new Exception("controle da carta");
        Exigir(tipos.Count == 1, "proteger a contagem também");

        await Novo("permissoes", Modelo());
        var foto = new Ficha("F-05", "Praça", "Lembrança", "foto", false);
        var carta = new Ficha("C-06", "Praça", "Convite", "carta", true);
        foreach (var f in new[] { foto, carta })
            await Enviar("PUT", $"permissoes/_doc/{f.codigo}", f);
        await Enviar("POST", "permissoes/_refresh");
        var permitidas = await Buscar("permissoes", new { query = Publicas(pedido) });
        Exigir(permitidas.Select(Id).SequenceEqual(["C-06"]), "ler a permissão de cada ficha");
        Console.WriteLine("segunda coleção: C-06");
    }
}
