using System.Collections.Concurrent;

static partial class Esteira
{
    public static async Task Aula10(bool erro, string[] args)
    {
        System.Threading.Lock porta = new();
        int saldo = 0, processadas = 0;
        var totais = new ConcurrentDictionary<int, int>();
        var juntos = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        void Creditar(int centavos)
        {
            lock (porta) saldo += centavos;
        }
        async Task Somar(int centavos)
        {
            int anterior = saldo;
            if (Interlocked.Increment(ref processadas) == 2) juntos.SetResult();
            await juntos.Task;
            if (erro) saldo = anterior + centavos;
            else Creditar(centavos);
            totais.AddOrUpdate(1, centavos, (_, soma) => soma + centavos);
        }
        await Task.WhenAll(Somar(790), Somar(250));
        Console.WriteLine($"linhas={processadas} saldo={saldo} conferência={totais[1]}");
        Exigir(processadas == 2 && saldo == 1040 && totais[1] == saldo, "atualização perdida");
    }
}
