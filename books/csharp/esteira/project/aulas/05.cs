static partial class Esteira
{
    public static Task Aula05(bool erro, string[] args)
    {
        ThreadPool.GetMaxThreads(out int teto, out int io);
        ThreadPool.GetMinThreads(out int piso, out int minIo);
        if (!ThreadPool.SetMinThreads(2, minIo) || !ThreadPool.SetMaxThreads(2, io))
            throw new Exception("não foi possível limitar o ensaio");
        using var entraram = new CountdownEvent(2);
        var liberar = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        Task[] lotes = Enumerable.Range(0, 2).Select(_ => Task.Run(async () =>
        {
            entraram.Signal();
            if (erro) liberar.Task.GetAwaiter().GetResult();
            else await liberar.Task;
        })).ToArray();

        bool cedo;
        Task sonda;
        try
        {
            if (!entraram.Wait(5000)) throw new Exception("trabalhadores ausentes");
            sonda = Task.Run(() => 1);
            cedo = sonda.Wait(1000);
            if (args.Contains("plantao")) Thread.Sleep(45000);
            Console.WriteLine($"pulso={cedo} fila={ThreadPool.PendingWorkItemCount}");
        }
        finally
        {
            liberar.SetResult();
            ThreadPool.SetMaxThreads(teto, io);
            ThreadPool.SetMinThreads(piso, minIo);
        }
        Task.WaitAll(lotes);
        sonda.GetAwaiter().GetResult();
        Exigir(cedo, "trabalhadores ocupados");
        return Task.CompletedTask;
    }
}
