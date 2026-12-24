using StackExchange.Redis;

static partial class Placar
{
    const string Atualize = """
        local anterior = redis.call('HGET', KEYS[1], 'v')
        local nova = ARGV[1]
        local function valida(v)
            return #v <= 19 and string.match(v, '^[1-9][0-9]*$')
                and (#v < 19 or v <= '9223372036854775807')
        end
        if not valida(nova) or (anterior and not valida(anterior)) then return -1 end
        if anterior and (#anterior > #nova or (#anterior == #nova and anterior >= nova)) then
            return 0
        end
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
        long validade = (long)await db.ExecuteAsync("PTTL", k);
        if (validade is <= 0 or > 60000) throw new Exception("perfil sem prazo válido");
        await db.ExecuteAsync("PEXPIRE", k, 20000);
        long limite = (long)await db.ExecuteAsync("PEXPIRETIME", k);
        if ((long)await db.ScriptEvaluateAsync(Atualize, [k], [nova.Versao, 99]) != 0)
            throw new Exception("reescreveu a mesma versão");
        if (erro) await db.HashSetAsync(k, "total", lenta.Total);
        else if ((long)await db.ScriptEvaluateAsync(Atualize, [k], [lenta.Versao, lenta.Total]) != 0)
            throw new Exception("aceitou versão anterior");
        int total = (int)await db.HashGetAsync(k, "total");
        Console.WriteLine($"após o atraso={total}");
        long versao = (long)await db.HashGetAsync(k, "v");
        Exigir(versao == 4 && total == 14, "versão antiga");

        if (limite <= 0 || limite != (long)await db.ExecuteAsync("PEXPIRETIME", k))
            throw new Exception("prazo alterado na recusa");

        await db.ExecuteAsync("PEXPIRE", k, 0);
        long aceita = (long)await db.ScriptEvaluateAsync(Atualize, [k], [lenta.Versao, lenta.Total]);
        long semMemoria = (long)await db.HashGetAsync(k, "v");
        int voltou = (int)await db.HashGetAsync(k, "total");
        Console.WriteLine($"após vencer={semMemoria}/{voltou}");
        if (aceita != 1 || semMemoria != 3 || voltou != 12)
            throw new Exception("perda do marcador");
        if ((long)await db.ScriptEvaluateAsync(Atualize, [k], [nova.Versao, nova.Total]) != 1 ||
            (long)await db.HashGetAsync(k, "v") != 4 || (int)await db.HashGetAsync(k, "total") != 14)
            throw new Exception("perfil não recuperado");

        RedisKey prova = "{areia}:versao:limite";
        await db.KeyDeleteAsync(prova);
        const long marco = 9_007_199_254_740_992;
        const string controle = "return tonumber(ARGV[1]) == tonumber(ARGV[2]) and 1 or 0";
        long iguais = (long)await db.ScriptEvaluateAsync(controle, [], [marco, marco + 1]);
        Exigir(iguais == 1, "controle de precisão");
        async Task Testar(RedisValue v, int pontos, long esperado)
        {
            long obtido = (long)await db.ScriptEvaluateAsync(Atualize, [prova], [v, pontos]);
            Exigir(obtido == esperado, "ordem das versões");
        }
        await Testar(9, 11, 1);
        await Testar(10, 12, 1);
        await Testar(9, 99, 0);
        await Testar(marco, 13, 1);
        await Testar(marco + 1, 14, 1);
        await Testar(marco, 99, 0);
        await Testar("09007199254740993", 99, -1);
        await Testar("9223372036854775808", 99, -1);
        long ultima = (long)await db.HashGetAsync(prova, "v");
        int pontosFinais = (int)await db.HashGetAsync(prova, "total");
        Console.WriteLine($"versão exata={ultima} total={pontosFinais}");
        Exigir(ultima == marco + 1 && pontosFinais == 14, "versão arredondada");
    }
}
