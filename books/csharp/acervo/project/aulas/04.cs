static partial class Acervo
{
    static object Modelo(bool novo = true) => new {
        settings = new {
            number_of_shards = 1, number_of_replicas = 0, refresh_interval = "-1",
            analysis = new {
                filter = new { raiz = new { type = "stemmer", language = "light_portuguese" } },
                analyzer = new { bairro = new { type = "custom", tokenizer = "standard",
                    filter = novo ? new[] { "lowercase", "asciifolding", "raiz" }
                                  : new[] { "lowercase" } } }
            }
        },
        mappings = new { dynamic = "strict", properties = new {
            codigo = new { type = "keyword" }, publico = new { type = "boolean" },
            tipo = new { type = "keyword" }, titulo = new { type = "text", analyzer = "bairro" },
            descricao = new { type = "text", analyzer = "bairro" }
        } }
    };

    public static async Task Aula04(bool erro, string[] args)
    {
        await Novo("palavras", Modelo(!erro));
        var termos = await Tokens("palavras/", "bairro", "Praças praca praça mercado");
        Console.WriteLine(string.Join(" | ", termos));
        if (erro && !termos.SequenceEqual(["praças", "praca", "praça", "mercado"]))
            throw new Exception("controle de minúsculas");
        Exigir(termos.Length == 4 && termos.Take(3).Distinct().Count() == 1
            && termos[3] != termos[0], "unir as três grafias");
    }
}
