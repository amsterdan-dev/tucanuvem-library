static partial class Placar
{
    public static async Task Aula07(bool erro, string[] args)
    {
        using var rede = await Conexao();
        var db = rede.GetDatabase();
        const string k = "{areia}:resumo";
        await db.ExecuteAsync("SET", k, "inicial", "EX", 60);
        await db.ExecuteAsync("EXPIRE", k, 20);
        long limite = (long)await db.ExecuteAsync("PEXPIRETIME", k);
        async Task<bool> Corrigir() =>
            !(await db.ExecuteAsync("SET", k, "corrigido", "XX", "KEEPTTL")).IsNull;
        if (erro) await db.ExecuteAsync("SET", k, "corrigido");
        else if (!await Corrigir()) throw new Exception("resumo já venceu");
        if (await db.StringGetAsync(k) != "corrigido") throw new Exception("valor não atualizado");
        long apos = (long)await db.ExecuteAsync("PEXPIRETIME", k);
        long ttl = (long)await db.ExecuteAsync("TTL", k);
        await db.ExecuteAsync("EXPIRE", k, 0);
        if (await Corrigir()) throw new Exception("correção recriou o resumo");
        long depois = (long)await db.ExecuteAsync("TTL", k);
        Console.WriteLine($"prazo={ttl} expirada={depois}");
        Console.WriteLine($"limite={limite} após={apos}");
        Exigir(limite == apos && ttl is > 0 and <= 20 && depois == -2, "chave sem prazo");
    }
}
