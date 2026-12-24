static partial class Esteira
{
    public static async Task Aula11(bool erro, string[] args)
    {
        using var vagas = new SemaphoreSlim(2, 2);
        var soltar = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        int entradas = 0;
        async Task Atender(bool recusar)
        {
            await vagas.WaitAsync();
            try
            {
                Interlocked.Increment(ref entradas);
                await soltar.Task;
                if (recusar) throw new IOException("lote recusado");
            }
            finally
            {
                if (!(erro && recusar)) vagas.Release();
            }
        }
        var primeiro = Atender(true);
        var segundo = Atender(false);
        var terceiro = Atender(false);
        bool respeitouLimite = entradas == 2 && vagas.CurrentCount == 0 && !terceiro.IsCompleted;
        soltar.SetResult();
        try { await Task.WhenAll(primeiro, segundo, terceiro).WaitAsync(TimeSpan.FromSeconds(5)); }
        catch (IOException e) when (e.Message == "lote recusado") {}
        if (!respeitouLimite || entradas != 3) throw new Exception("admissão");
        Console.WriteLine($"livres={vagas.CurrentCount}");
        Exigir(primeiro.IsFaulted && terceiro.IsCompletedSuccessfully && vagas.CurrentCount == 2,
                "permissão perdida");
    }
}
