using StackExchange.Redis;

static partial class Placar
{
    static async Task Projetar(IDatabase db, string k, IEnumerable<Lance> itens)
    {
        foreach (var item in itens)
            await db.SortedSetAddAsync(k, item.Equipe, -item.Total);
    }

    static async Task<long> Reconstruir(IDatabase db, Func<Task> intervalo, bool saltar = false)
    {
        var inicio = await Diario();
        long corte = inicio[^1].Versao;
        await db.KeyDeleteAsync(Nova);
        await Projetar(db, Nova, inicio);
        await intervalo();
        await using var mesa = await Abrir();
        await using var tx = await mesa.BeginTransactionAsync();
        await Valor(mesa, "SELECT pg_advisory_xact_lock(19)");
        var ultimos = await Diario(corte);
        if (!saltar) await Projetar(db, Nova, ultimos);
        await db.KeyRenameAsync(Nova, Ativa);
        await tx.CommitAsync();
        return ultimos.LastOrDefault()?.Versao ?? corte;
    }

    public static async Task Aula14(bool erro, string[] args)
    {
        await Preparar();
        using var rede = await Conexao();
        var db = rede.GetDatabase();
        long v = await Reconstruir(db, () => LanceNovo("corrigir", "lago", 6), erro);
        var linhas = await Quadro(db, Ativa);
        Console.WriteLine($"versão={v} posições={string.Join(",", linhas.Select(x => x.Lugar))}");
        var oficial = await Oficial();
        Exigir(v == 4 && linhas.SequenceEqual(oficial) && linhas.All(l => l.Lugar == 1),
               "correção ignorada");
    }
}
