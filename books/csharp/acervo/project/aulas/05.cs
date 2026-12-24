static partial class Acervo
{
    record Ficha(string codigo, string titulo, string descricao,
        string tipo = "foto", bool publico = true);
    static readonly Ficha[] bairro = [
        new("F-01", "Praça das Artes", "Dia de feira"),
        new("F-02", "Mercado", "Praça das Artes"),
        new("M-03", "Ponte", "Mercado", "mapa"),
        new("C-04", "Praça", "Carta pessoal", "carta", false)
    ];
    static async Task Semear(string nome, bool atual = true)
    {
        await Novo(nome, Modelo(atual));
        foreach (var f in bairro)
            await Enviar("PUT", $"{nome}/_doc/{f.codigo}", f);
        await Enviar("POST", nome + "/_refresh");
    }
    static bool MesmoConteudo(JsonNode? fonte, Ficha esperada) =>
        JsonNode.DeepEquals(fonte, JsonSerializer.SerializeToNode(esperada));

    static string Id(JsonNode? hit) => (string)hit!["_id"]!;

    public static async Task Aula05(bool erro, string[] args)
    {
        await Semear("campos");
        var chave = erro ? "f-01" : "F-01";
        var lista = await Buscar("campos", new { query = new { term = new { codigo = chave } } });
        Console.WriteLine($"código={chave} total={lista.Count}");
        if (erro && lista.Count != 0) throw new Exception("controle do código em minúscula");
        Exigir(lista.Count == 1 && Id(lista[0]) == "F-01", "recuperar exatamente F-01");
    }
}
