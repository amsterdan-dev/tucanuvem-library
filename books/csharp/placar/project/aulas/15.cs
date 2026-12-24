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
        if (!(await Quadro(outro, Ativa)).SequenceEqual(Esperado)) throw new Exception("painel inicial");
        await db.KeyDeleteAsync(Ativa);
        if (await outro.KeyExistsAsync(Ativa)) throw new Exception("apagão ausente");
        var pausou = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var retomar = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        Task<long> volta = Reconstruir(db, () =>
        {
            pausou.SetResult();
            return retomar.Task.WaitAsync(TimeSpan.FromSeconds(20));
        }, erro);
        await EsperarSinal(pausou.Task, volta, TimeSpan.FromSeconds(10));
        bool disponivel;
        try
        {
            var leitura = await Consultar(() => Quadro(outro, Ativa));
            var mesa = leitura.Linhas;
            Console.WriteLine($"chave ausente, fonte={leitura.Fonte}");
            var recibos = await Task.WhenAll(LanceNovo("f4", "lago", 8), LanceNovo("f4", "lago", 8));
            long ajuste = await LanceNovo("f5", "lago", -2);
            if (recibos is not [4, 4] || ajuste != 5) throw new Exception("recibos da final");
            disponivel = leitura.Fonte == "mesa" && mesa.SequenceEqual(Esperado) && (await Oficial()).All(x => x.Pontos == 18);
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
