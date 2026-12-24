using StackExchange.Redis;

static partial class Placar
{
    static async Task Montar(IDatabase db, string chave, IEnumerable<Linha> linhas, bool erro = false)
    {
        await db.KeyDeleteAsync(chave);
        foreach (var l in linhas)
            await db.SortedSetAddAsync(chave, l.Equipe, erro ? l.Pontos : -l.Pontos);
    }

    static async Task<Linha[]> Quadro(IDatabase db, string chave, bool erro = false)
    {
        var itens = await db.SortedSetRangeByRankWithScoresAsync(chave, 0, -1,
            erro ? Order.Descending : Order.Ascending);
        var saida = new List<Linha>();
        foreach (var item in itens)
        {
            int pontos = checked((int)(erro ? item.Score : -item.Score));
            long lugar = saida.Count > 0 && saida[^1].Pontos == pontos ? saida[^1].Lugar : saida.Count + 1;
            saida.Add(new(item.Element.ToString(), pontos, lugar));
        }
        return saida.ToArray();
    }

    public static async Task Aula03(bool erro, string[] args)
    {
        using var rede = await Conexao();
        var db = rede.GetDatabase();
        const string chave = "{areia}:geral";
        await Montar(db, chave, Esperado, erro);
        var itens = await Quadro(db, chave, erro);
        long? indice = await db.SortedSetRankAsync(chave, "duna",
            erro ? Order.Descending : Order.Ascending);
        Console.WriteLine($"ordem={string.Join(",", itens.Select(x => x.Equipe))} índice={indice}");
        Exigir(itens.SequenceEqual(Esperado) && indice == 1, "ordem invertida");
    }
}
