static partial class Placar
{
    public static async Task Aula15(bool erro, string[] args)
    {
        await Preparar();
        using var painel = await Conexao();
        using var leitor = await Conexao();
        var db = painel.GetDatabase();
        var outro = leitor.GetDatabase();
        await Reconstruir(db, () => Task.CompletedTask);
        await db.KeyDeleteAsync([Ativa,Nova]);
        var pausou = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var retomar = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        Task<long> volta = Reconstruir(db, () =>
        {
            pausou.SetResult();
            return retomar.Task.WaitAsync(TimeSpan.FromSeconds(20));
        }, erro);
        await pausou.Task.WaitAsync(TimeSpan.FromSeconds(10));
        bool disponivel;
        try
        {
            var antes = await Quadro(outro, Ativa);
            var mesa = antes.Length == 0 ? await Oficial() : antes;
            await Task.WhenAll(LanceNovo("f4", "lago", 8), LanceNovo("f4", "lago", 8));
            await LanceNovo("f5", "lago", -2);
            disponivel = mesa.SequenceEqual(Esperado) && (await Oficial()).All(x => x.Pontos == 18);
        }
        finally { retomar.TrySetResult(); }
        long corte = await volta;
        var final = await Quadro(outro, Ativa);
        var fonte = await Oficial();
        foreach (var l in final) Console.WriteLine($"{l.Equipe} {l.Pontos} lugar={l.Lugar}");
        Exigir(disponivel && corte == 5 && fonte.Length == 3 && fonte.All(l => l.Lugar == 1) &&
            final.SequenceEqual(fonte), "final divergente");
    }
}
