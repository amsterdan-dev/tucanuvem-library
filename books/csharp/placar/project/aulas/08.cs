using StackExchange.Redis;

static partial class Placar
{
    const string Atualize = """
        local anterior = redis.call('HGET', KEYS[1], 'v')
        if anterior and tonumber(anterior) >= tonumber(ARGV[1]) then return 0 end
        redis.call('HSET', KEYS[1], 'v', ARGV[1], 'total', ARGV[2])
        redis.call('EXPIRE', KEYS[1], 60)
        return 1
        """;

    public static async Task Aula08(bool erro, string[] args)
    {
        await Preparar();
        using var rede = await Conexao();
        var db = rede.GetDatabase();
        RedisKey k = "{areia}:versao:lago";
        await db.KeyDeleteAsync(k);
        var lenta = (await Diario())[^1];
        await LanceNovo("f", "lago", 2);
        var nova = (await Diario())[^1];
        await db.ScriptEvaluateAsync(Atualize, [k], [nova.Versao, nova.Total]);
        if (erro) await db.HashSetAsync(k, "total", lenta.Total);
        else await db.ScriptEvaluateAsync(Atualize, [k], [lenta.Versao, lenta.Total]);
        int total = (int)await db.HashGetAsync(k, "total");
        Console.WriteLine($"após o atraso={total}");
        Exigir(total == 14, "versão antiga");
    }
}
