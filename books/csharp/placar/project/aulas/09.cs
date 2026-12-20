static partial class Placar
{
    public static async Task Aula09(bool erro, string[] args)
    {
        using var a = await Conexao();
        using var b = await Conexao();
        var um = a.GetDatabase();
        var dois = b.GetDatabase();
        const string k = "{areia}:preparo";
        await um.KeyDeleteAsync(k);
        string x = Guid.NewGuid().ToString("N"), y = Guid.NewGuid().ToString("N");
        var primeira = await um.ExecuteAsync("SET", k, x, "NX", "PX", 30000);
        var recusada = await dois.ExecuteAsync("SET", k, y, "NX", "PX", 30000);
        await um.ExecuteAsync("PEXPIRE", k, 0);
        var segunda = await dois.ExecuteAsync("SET", k, y, "NX", "PX", 30000);
        const string liberar = """
            if redis.call('GET', KEYS[1]) == ARGV[1] then
                return redis.call('DEL', KEYS[1])
            end
            return 0
            """;
        if (erro) await um.KeyDeleteAsync(k);
        else await um.ScriptEvaluateAsync(liberar, [k], [x]);
        bool preservou = await dois.StringGetAsync(k) == y;
        long removidas = (long)await dois.ScriptEvaluateAsync(liberar, [k], [y]);
        var terceira = await um.ExecuteAsync("SET", k, x, "NX", "PX", 30000);
        Console.WriteLine($"concorrente esperou={recusada.IsNull} nova dona={preservou}");
        Exigir(!primeira.IsNull && recusada.IsNull && !segunda.IsNull && preservou &&
               removidas == 1 && !terceira.IsNull, "chave da vizinha");
    }
}
