static class Trabalhadores
{
    public static int Observar(bool bloquear)
    {
        if (Thread.CurrentThread.IsThreadPoolThread) return 29;
        ThreadPool.GetMinThreads(out _, out int minIO);
        ThreadPool.GetMaxThreads(out _, out int maxIO);
        if (!ThreadPool.SetMinThreads(1, minIO) || !ThreadPool.SetMaxThreads(2, maxIO))
            return 29;

        using var iniciados = new CountdownEvent(2);
        using var liberar = new ManualResetEventSlim(false);
        using var entregue = new ManualResetEventSlim(false);
        var resposta = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        Task Atender() => Task.Run(async () =>
        {
            iniciados.Signal();
            if (bloquear) liberar.Wait();
            else await resposta.Task;
        });

        Task um = Atender(), dois = Atender();
        Task? recibo = null;
        try
        {
            if (!iniciados.Wait(TimeSpan.FromSeconds(5))) return 29;
            recibo = Task.Run(() => entregue.Set());
            bool chegou = entregue.Wait(TimeSpan.FromSeconds(1));
            ThreadPool.GetAvailableThreads(out int livres, out _);
            long fila = ThreadPool.PendingWorkItemCount;
            Console.WriteLine($"recibo={chegou} livres={livres} fila={fila}");
            if (!chegou && livres == 0 && fila >= 1) return 28;
            return chegou ? 0 : 29;
        }
        finally
        {
            liberar.Set();
            resposta.TrySetResult();
            Task.WaitAll(um, dois, recibo ?? Task.CompletedTask);
            Console.WriteLine($"após abertura recibo={entregue.IsSet}");
        }
    }
}
