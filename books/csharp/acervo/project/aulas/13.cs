static partial class Acervo
{
    static object Ligar(string nome) => new { add = new { index = nome, alias = "consulta" } };
    static object Soltar(string nome) => new { remove = new { index = nome, alias = "consulta" } };
    static async Task Trocar(params object[] actions)
    {
        var r = await Enviar("POST", "_aliases", new { actions });
        Exigir((bool)r["acknowledged"]!, "troca sem confirmação");
    }
    static async Task<string> Consultar()
    {
        var r = await Enviar("POST", "consulta/_search?allow_partial_search_results=false",
            new { query = Publicas(Pedido("ponte")) }, 404);
        if ((int?)r["status"] == 404) return "ausente";
        Exigir(!(bool)r["timed_out"]!, "consulta incompleta");
        var hit = r["hits"]!["hits"]!.AsArray().Single();
        Exigir(Id(hit) == "M-03", "outra ponte");
        return (string)hit!["_index"]!;
    }
    public static async Task Aula13(bool erro, string[] args)
    {
        await using var db = await Abrir();
        await Preparar(db);
        await Trocar(Ligar("antiga"));
        if (!await Igual(db, "nova")) throw new Exception("candidata atrasada");
        var inicio = await Consultar();
        var emCurso = Enumerable.Range(0, 8).Select(_ => Consultar()).ToList();
        if (erro)
        {
            await Trocar(Soltar("antiga"));
            emCurso.Add(Consultar());
            await emCurso.Last();
            await Trocar(Ligar("nova"));
        }
        else await Trocar(Soltar("antiga"), Ligar("nova"));
        var respostas = await Task.WhenAll(emCurso);
        var fim = await Consultar();
        if (!await Igual(db, "consulta")) throw new Exception("conteúdo incorreto");
        Console.WriteLine($"{inicio} | {string.Join(",", respostas)} | {fim}");
        if (inicio != "antiga" || fim != "nova" || (erro && respostas[^1] != "ausente"))
            throw new Exception("controle da troca");
        Exigir(respostas.All(s => s is "antiga" or "nova"),
            "manter o endereço durante a troca");
    }
}
