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
        async Task ConferirPrazo()
        {
            long restante = (long)await um.ExecuteAsync("PTTL", k);
            if (restante is <= 0 or > 30000) throw new Exception("reserva sem prazo válido");
        }
        var primeira = await um.ExecuteAsync("SET", k, x, "NX", "PX", 30000);
        await ConferirPrazo();
        var recusada = await dois.ExecuteAsync("SET", k, y, "NX", "PX", 30000);
        await um.ExecuteAsync("PEXPIRE", k, 0);
        var segunda = await dois.ExecuteAsync("SET", k, y, "NX", "PX", 30000);
        await ConferirPrazo();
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
        string z = Guid.NewGuid().ToString("N");
        var terceira = await um.ExecuteAsync("SET", k, z, "NX", "PX", 30000);
        await ConferirPrazo();
        long repetida = (long)await um.ScriptEvaluateAsync(liberar, [k], [x]);
        if (repetida != 0 || await um.StringGetAsync(k) != z)
            throw new Exception("uma liberação antiga apagou a nova reserva");
        Console.WriteLine($"concorrente esperou={recusada.IsNull} nova dona={preservou}");
        Exigir(!primeira.IsNull && recusada.IsNull && !segunda.IsNull && preservou &&
               removidas == 1 && !terceira.IsNull, "chave da vizinha");
    }
}
