sealed class Portaria(int limite) : IDisposable
{
    readonly SemaphoreSlim vagas = new(limite, limite);
    public int Livres => vagas.CurrentCount;

    public async Task Usar(Func<Task> trabalho, CancellationToken ct, bool reter = false)
    {
        await vagas.WaitAsync(ct);
        try
        {
            ct.ThrowIfCancellationRequested();
            await trabalho();
        }
        finally { if (!reter) vagas.Release(); }
    }

    public void Dispose() => vagas.Dispose();

    public static async Task<int> Provar(bool reter)
    {
        using var porta = new Portaria(2);
        var abrir = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        Task primeira = porta.Usar(async () =>
        {
            await abrir.Task;
            throw new InvalidDataException("cotação rejeitada");
        }, CancellationToken.None, reter);
        Task segunda = porta.Usar(() => abrir.Task, CancellationToken.None);

        int passou = 0;
        Task Contar()
        {
            Interlocked.Increment(ref passou);
            return Task.CompletedTask;
        }
        using var saida = new CancellationTokenSource();
        Task terceira = porta.Usar(Contar, saida.Token);
        Task quarta = porta.Usar(Contar, CancellationToken.None);
        bool bloqueadas = !terceira.IsCompleted && !quarta.IsCompleted && porta.Livres == 0;
        saida.Cancel();
        try { await terceira; }
        catch (OperationCanceledException) when (saida.IsCancellationRequested) { }
        Console.WriteLine($"na fila cancelada={terceira.IsCanceled} livres={porta.Livres}");
        abrir.SetResult();
        try { await Task.WhenAll(primeira, segunda, quarta); }
        catch (InvalidDataException e) { Console.WriteLine(e.Message); }
        Console.WriteLine($"executadas da fila={passou} livres={porta.Livres}");
        if (!bloqueadas || !terceira.IsCanceled || !primeira.IsFaulted || passou != 1) return 24;
        return porta.Livres == 2 ? 0 : 23;
    }
}
