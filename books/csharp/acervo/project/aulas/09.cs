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
            Exigir(!(bool)volta["errors"]!, "reparo recusado");
        }
        await Enviar("POST", "lote/_refresh");
        var achados = await Buscar("lote", new { version = true });
        Exigir(achados.Count == 2 && achados.All(h => (int)h!["_version"]! == 1),
            "confirmar cada ação do lote");
    }
}
