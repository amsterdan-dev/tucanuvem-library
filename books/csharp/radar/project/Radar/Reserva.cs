static class Reserva
{
    public static async Task<int> Disputar(bool atomica)
    {
        int livres = 1, leituras = 0;
        var abrir = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        async Task<bool> Tentar()
        {
            int visto = Volatile.Read(ref livres);
            if (Interlocked.Increment(ref leituras) == 2) abrir.TrySetResult();
            await abrir.Task.WaitAsync(TimeSpan.FromSeconds(4));
            if (visto != 1) return false;
            if (atomica)
                return Interlocked.CompareExchange(ref livres, 0, 1) == 1;
            Volatile.Write(ref livres, 0);
            return true;
        }

        var aceites = await Task.WhenAll(Tentar(), Tentar());
        int vendas = aceites.Count(sim => sim);
        Console.WriteLine($"leituras={leituras} vendas={vendas} livres={livres}");
        if (leituras != 2 || vendas != 1 || livres != 0) return 25;
        return await ComTitular() ? 0 : 25;
    }

    static async Task<bool> ComTitular()
    {
        var trava = new System.Threading.Lock();
        var abrir = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        int prontas = 0, saldo = 1;
        string? titular = null;

        async Task<string?> Pedir(string nome)
        {
            if (Interlocked.Increment(ref prontas) == 2) abrir.SetResult();
            await abrir.Task.WaitAsync(TimeSpan.FromSeconds(4));
            lock (trava)
            {
                if (saldo == 0) return null;
                titular = nome;
                saldo--;
                return nome;
            }
        }

        var respostas = await Task.WhenAll(Pedir("Lia"), Pedir("Davi"));
        var recibos = respostas.Where(nome => nome is not null).ToArray();
        bool confere = recibos.Length == 1 && recibos[0] == titular;
        Console.WriteLine($"recibos={recibos.Length} saldo={saldo} titular correto={confere}");
        return saldo == 0 && confere;
    }
}
