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
        return leituras == 2 && vendas == 1 && livres == 0 ? 0 : 25;
    }
}
