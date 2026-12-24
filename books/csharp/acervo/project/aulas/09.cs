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
        Exigir((bool)r["errors"]! && acoes.Count == 2 &&
            (int)acoes[0]["status"]! == 201 && (string)acoes[0]["_id"]! == "F-01" &&
            (int)acoes[1]["status"]! == 400 && (string)acoes[1]["_id"]! == "F-02", "lote controle");
        Console.WriteLine(acoes[1]["error"]?.ToJsonString());
        if (!erro)
        {
            var volta = await Enviar("POST", "lote/_bulk", Par("F-02", bairro[1]));
            var recibo = volta["items"]!.AsArray().Single()!["index"]!;
            Exigir(!(bool)volta["errors"]! && (int)recibo["status"]! == 201 &&
                (string)recibo["_id"]! == "F-02", "reparo recusado");
        }
        await Enviar("POST", "lote/_refresh");
        var achados = await Buscar("lote", new { version = true });
        foreach (var h in achados)
            Console.WriteLine($"{Id(h)} versão={h!["_version"]}");
        if (erro && (achados.Count != 1 || Id(achados[0]) != "F-01" ||
            !MesmoConteudo(achados[0]!["_source"], bairro[0])))
            throw new Exception("controle do lote parcial");
        Exigir(achados.Count == 2 && bairro.Take(2).All(f => achados.Any(h =>
            Id(h) == f.codigo && (int)h!["_version"]! == 1 && MesmoConteudo(h["_source"], f))),
            "confirmar cada ação do lote");
    }
}
