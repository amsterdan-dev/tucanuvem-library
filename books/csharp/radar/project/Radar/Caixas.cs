static class Caixas
{
    public static async Task<int> Executar(bool circular)
    {
        using var a = new SemaphoreSlim(1, 1);
        using var b = new SemaphoreSlim(1, 1);
        using var sair = new CancellationTokenSource();
        var juntos = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        int entraram = 0, bloqueios = 0, feitos = 0;

        async Task Reservar(SemaphoreSlim um, SemaphoreSlim dois)
        {
            await um.WaitAsync(sair.Token);
            try
            {
                if (circular)
                {
                    if (Interlocked.Increment(ref entraram) == 2) juntos.SetResult();
                    await juntos.Task.WaitAsync(sair.Token);
                }
                else await Task.Yield();

                Task segunda = dois.WaitAsync(sair.Token);
                if (circular && !segunda.IsCompleted &&
                    Interlocked.Increment(ref bloqueios) == 2)
                    sair.Cancel();
                await segunda;
                try
                {
                    sair.Token.ThrowIfCancellationRequested();
                    Interlocked.Increment(ref feitos);
                }
                finally { dois.Release(); }
            }
            finally { um.Release(); }
        }

        sair.CancelAfter(TimeSpan.FromSeconds(5));
        var par = Task.WhenAll(Reservar(a, b), circular ? Reservar(b, a) : Reservar(a, b));
        try { await par; }
        catch (OperationCanceledException) when (sair.IsCancellationRequested) { }
        Console.WriteLine($"esperas={bloqueios} feitos={feitos} livres={a.CurrentCount + b.CurrentCount}");
        if (a.CurrentCount + b.CurrentCount != 2) return 27;
        if (bloqueios == 2 && par.IsCanceled && feitos == 0) return 26;
        return feitos == 2 && par.IsCompletedSuccessfully ? 0 : 27;
    }
}
