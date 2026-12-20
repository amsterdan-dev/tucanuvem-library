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
        if ((long)await db.ScriptEvaluateAsync(Atualize, [k], [lenta.Versao, lenta.Total]) != 1)
            throw new Exception("primeira escrita");
        await LanceNovo("f", "lago", 2);
        var nova = (await Diario())[^1];
        if ((long)await db.ScriptEvaluateAsync(Atualize, [k], [nova.Versao, nova.Total]) != 1)
            throw new Exception("atualização recusada");
        if ((long)await db.ScriptEvaluateAsync(Atualize, [k], [nova.Versao, 99]) != 0)
            throw new Exception("reescreveu a mesma versão");
        if (erro) await db.HashSetAsync(k, "total", lenta.Total);
        else if ((long)await db.ScriptEvaluateAsync(Atualize, [k], [lenta.Versao, lenta.Total]) != 0)
            throw new Exception("aceitou versão anterior");
        int total = (int)await db.HashGetAsync(k, "total");
        Console.WriteLine($"após o atraso={total}");
        long versao = (long)await db.HashGetAsync(k, "v");
        Exigir(versao == 4 && total == 14, "versão antiga");
    }
}
