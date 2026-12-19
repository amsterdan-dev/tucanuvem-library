using StackExchange.Redis;

static partial class Placar
{
    static async Task<ConnectionMultiplexer> Conexao(string host = "redis", int porta = 6379)
    {
        var cfg = new ConfigurationOptions
        {
            EndPoints = { { host, porta } }, ConnectRetry = 0, ConnectTimeout = 3000,
            Password = (await File.ReadAllTextAsync("/chave/local")).Trim(),
            AbortOnConnectFail = true
        };
        return await ConnectionMultiplexer.ConnectAsync(cfg);
    }

    public static async Task Aula02(bool erro, string[] args)
    {
        using var rede = await Conexao();
        var a = rede.GetDatabase();
        var b = rede.GetDatabase();
        string Chave(string prova) => erro ? "equipe:caju" : $"placar:{prova}:equipe:caju";
        await a.StringSetAsync(Chave("areia"), 18);
        await b.StringSetAsync(Chave("grama"), 9);
        int areia = (int)await b.StringGetAsync(Chave("areia"));
        int grama = (int)await a.StringGetAsync(Chave("grama"));
        Console.WriteLine($"areia={areia} grama={grama}");
        Exigir(areia == 18 && grama == 9, "provas misturadas");
    }
}
