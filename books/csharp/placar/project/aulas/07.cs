static partial class Placar
{
    public static async Task Aula07(bool erro, string[] args)
    {
        using var rede = await Conexao();
        var db = rede.GetDatabase();
        const string k = "{areia}:resumo";
        await db.ExecuteAsync("SET", k, "inicial", "EX", 60);
        if (erro) await db.ExecuteAsync("SET", k, "corrigido");
        else await db.ExecuteAsync("SET", k, "corrigido", "KEEPTTL");
        long ttl = (long)await db.ExecuteAsync("TTL", k);
        await db.ExecuteAsync("EXPIRE", k, 0);
        long depois = (long)await db.ExecuteAsync("TTL", k);
        Console.WriteLine($"prazo={ttl} expirada={depois}");
        Exigir(ttl is > 0 and <= 60 && depois == -2, "chave sem prazo");
    }
}
