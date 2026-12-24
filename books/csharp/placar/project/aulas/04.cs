using StackExchange.Redis;

static partial class Placar
{
    public static async Task Aula04(bool erro, string[] args)
    {
        using var rede = await Conexao();
        var db = rede.GetDatabase();
        const string chave = "{areia}:pontos";
        var oito = Enumerable.Range(1, 8).Select(i => new Linha($"t{i}", 20, 2));
        await Montar(db, chave, oito.Append(new("sol", 21, 1)).Append(new("lua", 10, 10)));
        var topo = await db.SortedSetRangeByRankWithScoresAsync(chave, 0, 0);
        var primeiros = await db.SortedSetRangeByScoreAsync(chave, double.NegativeInfinity, topo.Single().Score);
        if (primeiros.Length != 1 || primeiros[0] != "sol") throw new Exception("primeiro lugar");
        var inicio = await db.SortedSetRangeByRankWithScoresAsync(chave, 0, 2);
        var ultima = inicio[^1].Score;
        var nomes = erro ? inicio.Select(x => x.Element).ToArray()
                         : await db.SortedSetRangeByScoreAsync(chave, double.NegativeInfinity, ultima);
        var melhores = await db.SortedSetLengthAsync(chave, double.NegativeInfinity, ultima, Exclude.Stop);
        Console.WriteLine($"registros={nomes.Length} posição do empate={melhores + 1}");
        var esperadas = oito.Select(l => l.Equipe).Prepend("sol");
        Exigir(nomes.Select(x => x.ToString()).SequenceEqual(esperadas)
               && melhores == 1, "corte no empate");
    }
}
