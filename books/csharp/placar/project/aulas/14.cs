using StackExchange.Redis;

static partial class Placar
{
    static async Task Projetar(IDatabase db, string k, IEnumerable<Lance> itens)
    {
        foreach (var item in itens)
            await db.SortedSetAddAsync(k, item.Equipe, -item.Total);
    }

    static async Task<long> Reconstruir(IDatabase db, Func<Task> intervalo, bool saltar = false,
                                        Func<Task>? primeira = null, bool perder = false,
                                        Func<Task>? conferirBloqueio = null)
    {
        string chave = $"{Nova}:{Guid.NewGuid():N}";
        try
        {
            var inicio = await Diario();
            long corte = inicio[^1].Versao;
            await Projetar(db, chave, inicio.Take(1));
            if (primeira is not null) await primeira();
            await Projetar(db, chave, inicio.Skip(1));
            var nomes = inicio.Select(l => l.Equipe).ToHashSet(StringComparer.Ordinal);
            await intervalo();
            if (perder) await db.KeyDeleteAsync(chave);
            await using var mesa = await Abrir();
            await using var tx = await mesa.BeginTransactionAsync();
            await Valor(mesa, "SELECT pg_advisory_xact_lock(19)");
            if (conferirBloqueio is not null) await conferirBloqueio();
            var ultimos = await LerDiario(mesa, corte);
            if (!saltar) await Projetar(db, chave, ultimos);
            if (conferirBloqueio is not null) await conferirBloqueio();
            foreach (var l in ultimos) nomes.Add(l.Equipe);
            const string trocar = """
                if redis.call('ZCARD', KEYS[1]) ~= tonumber(ARGV[1]) then return 0 end
                redis.call('RENAME', KEYS[1], KEYS[2])
                return 1
                """;
            if ((long)await db.ScriptEvaluateAsync(trocar, [chave, Ativa], [nomes.Count]) != 1)
                throw new InvalidOperationException("rascunho incompleto");
            if (await db.KeyExistsAsync(chave)) throw new Exception("troca omitida");
            if (conferirBloqueio is not null) await conferirBloqueio();
            await tx.CommitAsync();
            return ultimos.LastOrDefault()?.Versao ?? corte;
        }
        finally { await db.KeyDeleteAsync(chave); }
    }

    static async Task EsperarSinal(Task sinal, Task trabalho, TimeSpan prazo)
    {
        if (await Task.WhenAny(sinal, trabalho).WaitAsync(prazo) == sinal) return;
        await trabalho;
        throw new InvalidOperationException("reconstrução terminou sem sinal");
    }

    static async Task Disputar(IDatabase db, Linha[] oficial)
    {
        var prazo = TimeSpan.FromSeconds(15);
        var completa = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var parcial = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var liberarA = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var liberarB = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var a = Reconstruir(db, () =>
        {
            completa.SetResult();
            return liberarA.Task.WaitAsync(prazo);
        });
        await EsperarSinal(completa.Task, a, prazo);
        var b = Reconstruir(db, () => Task.CompletedTask, primeira: () =>
        {
            parcial.SetResult();
            return liberarB.Task.WaitAsync(prazo);
        });
        try
        {
            await EsperarSinal(parcial.Task, b, prazo);
            if (!(await Quadro(db, Ativa)).SequenceEqual(oficial)) throw new Exception("durante B");
            liberarA.SetResult();
            if (await a != 4 || !(await Quadro(db, Ativa)).SequenceEqual(oficial))
                throw new Exception("após A");
        }
        finally
        {
            liberarA.TrySetResult();
            liberarB.TrySetResult();
            await Task.WhenAll(a, b);
        }
        if (await b != 4 || !(await Quadro(db, Ativa)).SequenceEqual(oficial))
            throw new Exception("após B");
        Console.WriteLine("duas publicações completas");
    }

    public static async Task Aula14(bool erro, string[] args)
    {
        await Preparar();
        using var rede = await Conexao();
        var db = rede.GetDatabase();
        // A abertura da conexão de inspeção pertence apenas a este ensaio sem fila.
        static async Task ConferirBloqueio()
        {
            await using var fiscal = await Abrir();
            if (await Valor(fiscal, "SELECT pg_try_advisory_xact_lock(19)") is not false)
                throw new Exception("janela aberta na publicação");
        }
        long v = await Reconstruir(db, () => LanceNovo("corrigir", "lago", 6), erro,
            conferirBloqueio: ConferirBloqueio);
        var linhas = await Quadro(db, Ativa);
        Console.WriteLine($"versão={v} posições={string.Join(",", linhas.Select(x => x.Lugar))}");
        var oficial = await Oficial();
        Exigir(v == 4 && linhas.SequenceEqual(oficial) && linhas.All(l => l.Lugar == 1),
               "correção ignorada");
        await Disputar(db, oficial);
        try
        {
            await Reconstruir(db, () => LanceNovo("quinta", "lago", 1), perder: true);
            throw new Exception("rascunho perdido aceito");
        }
        catch (InvalidOperationException e) when (e.Message == "rascunho incompleto") { }
        if (!(await Quadro(db, Ativa)).SequenceEqual(oficial))
            throw new Exception("publicou uma equipe sozinha");
        if (await Reconstruir(db, () => Task.CompletedTask) != 5 ||
            !Enumerable.SequenceEqual(await Quadro(db, Ativa), await Oficial()))
            throw new Exception("não reconstruiu após perda");
        Console.WriteLine("rascunho perdido recusado, versão 5 reconstruída");
    }
}
