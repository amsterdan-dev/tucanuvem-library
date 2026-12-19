using StackExchange.Redis;

static partial class Placar
{
    const string Ativa = "{final}:ao-vivo";
    const string Nova = "{final}:rascunho";

    public static async Task Aula13(bool erro, string[] args)
    {
        using var rede = await Conexao();
        var db = rede.GetDatabase();
        await Montar(db, Ativa, Esperado);
        string destino = erro ? Ativa : Nova;
        await db.KeyDeleteAsync(destino);
        await db.SortedSetAddAsync(destino, "lago", -20);
        var noMeio = await Quadro(db, Ativa);
        await db.SortedSetAddAsync(destino, "caju", -18);
        await db.SortedSetAddAsync(destino, "duna", -18);
        if (!erro) await db.KeyRenameAsync(Nova, Ativa);
        var fim = await Quadro(db, Ativa);
        Console.WriteLine($"durante={noMeio.Length} depois={fim.Length}");
        Exigir(noMeio.SequenceEqual(Esperado) && fim.SequenceEqual([
            new Linha("lago", 20, 1), new Linha("caju", 18, 2), new Linha("duna", 18, 2)
        ]), "publicação parcial");
    }
}
