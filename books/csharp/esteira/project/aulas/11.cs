static partial class Esteira
{
    public static async Task Aula11(bool erro, string[] args)
    {
        using var vagas = new SemaphoreSlim(2, 2);
        var soltar = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        async Task Atender(bool recusar)
        {
            await vagas.WaitAsync();
            try
            {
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
        if (vagas.CurrentCount != 0 || terceiro.IsCompleted) throw new Exception("admissão");
        soltar.SetResult();
        try { await Task.WhenAll(primeiro, segundo, terceiro).WaitAsync(TimeSpan.FromSeconds(5)); }
        catch (IOException e) when (e.Message == "lote recusado") {}
        Console.WriteLine($"livres={vagas.CurrentCount}");
        Exigir(primeiro.IsFaulted && terceiro.IsCompletedSuccessfully && vagas.CurrentCount == 2,
                "permissão perdida");
    }
}
