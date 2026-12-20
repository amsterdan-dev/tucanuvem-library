static partial class Acervo
{
    public static async Task Aula09(bool erro, string[] args)
    {
        await Novo("lote", Modelo());
        string Linha(object obj) => JsonSerializer.Serialize(obj) + "\n";
        string Par(string id, object ficha) => Linha(new { index = new { _id = id } }) + Linha(ficha);
        var lote = Par("F-01", bairro[0]) + Par("F-02", new { titlo = "Mercado" });
        var r = await Enviar("POST", "lote/_bulk", lote);
        var acoes = r["items"]!.AsArray().Select(i => i!["index"]!).ToList();
        Console.WriteLine($"erros={r["errors"]} ações={string.Join(",", acoes.Select(a => a["status"]))}");
        Exigir((bool)r["errors"]! && (int)acoes[0]["status"]! == 201 &&
            (int)acoes[1]["status"]! == 400 && (string)acoes[1]["_id"]! == "F-02", "lote controle");
        if (!erro)
        {
            var volta = await Enviar("POST", "lote/_bulk", Par("F-02", bairro[1]));
            var recibo = volta["items"]!.AsArray().Single()!["index"]!;
            Exigir(!(bool)volta["errors"]! && (int)recibo["status"]! == 201 &&
                (string)recibo["_id"]! == "F-02", "reparo recusado");
        }
        await Enviar("POST", "lote/_refresh");
        var achados = await Buscar("lote", new { version = true });
        Exigir(achados.Count == 2 && bairro.Take(2).All(f => achados.Any(h =>
            Id(h) == f.codigo && (int)h!["_version"]! == 1 && h["_source"]!.Deserialize<Ficha>() == f)),
            "confirmar cada ação do lote");
    }
}
