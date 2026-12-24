static partial class Acervo
{
    static async Task<string[]> Tokens(string rota, string analisador, string texto)
    {
        var doc = await Enviar("POST", rota + "_analyze", new { analyzer = analisador, text = texto });
        return doc["tokens"]!.AsArray().Select(t => (string)t!["token"]!).ToArray();
    }
    public static async Task Aula03(bool erro, string[] args)
    {
        var termos = await Tokens("", "standard", "PRAÇA-Das Artes!");
        Console.WriteLine(string.Join(" | ", termos));
        if (erro && !termos.SequenceEqual(["praça", "das", "artes"]))
            throw new Exception("controle do analisador padrão");
        Exigir(termos.SequenceEqual([erro ? "praca" : "praça", "das", "artes"]),
            "preservar o acento na análise padrão");
    }
}
