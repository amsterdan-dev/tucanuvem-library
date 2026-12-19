using StackExchange.Redis;

static partial class Placar
{
    public static async Task Aula11(bool erro, string[] args)
    {
        using var rede = await Conexao();
        var db = rede.GetDatabase();
        RedisKey x = "{areia}:lago", y = "{areia}:duna";
        var p = db.StringSetAsync(x, 12);
        var q = db.StringSetAsync(y, 18);
        await Task.WhenAll(p, q);
        if (erro) await db.StringSetAsync(x, 13);
        else await db.ScriptEvaluateAsync("""
            redis.call('SET',KEYS[1],13)
            redis.call('SET',KEYS[2],17)
            return 1
            """, [x,y]);
        var foto = await db.StringGetAsync([x, y]);
        if (erro) await db.StringSetAsync(y, 17);
        int soma = (int)foto[0] + (int)foto[1];
        Console.WriteLine($"soma durante a troca={soma}");
        Exigir(soma == 30 && (int)foto[0] == 13 && (int)foto[1] == 17, "quadro pela metade");
    }
}
