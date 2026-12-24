static partial class Acervo
{
    static Task<JsonNode> Projetar(string nome, Ficha f, long versao, bool proteger = true) =>
        Enviar("PUT", $"{nome}/_doc/{f.codigo}" +
            (proteger ? $"?version_type=external&version={versao}" : ""), f, 409);

    public static async Task Aula10(bool erro, string[] args)
    {
        await Novo("tempo", Modelo());
        var atual = bairro[0] with { titulo = "Praça Nova" };
        await Projetar("tempo", atual, 5);
        var antigo = await Projetar("tempo", bairro[0], 3, !erro);
        var lido = await Enviar("GET", "tempo/_doc/F-01");
        var resultado = (string?)antigo["result"] ?? antigo["status"]!.ToString();
        Console.WriteLine($"atraso={resultado} título={lido["_source"]!["titulo"]}");
        if (erro && (resultado != "updated" || !MesmoConteudo(lido["_source"], bairro[0])))
            throw new Exception("controle do atraso");
        Exigir((int?)antigo["status"] == 409 && (long)lido["_version"]! == 5 &&
            MesmoConteudo(lido["_source"], atual), "conservar a versão mais nova");
    }
}
