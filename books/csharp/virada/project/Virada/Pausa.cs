static class Pausa
{
    public static int Ocupados;

    public static async Task Aguardar(CancellationToken parada, CancellationToken ct)
    {
        Interlocked.Increment(ref Ocupados);
        try
        {
            var sinal = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            using var registro = parada.Register(() => sinal.TrySetResult());
            await sinal.Task.WaitAsync(TimeSpan.FromSeconds(40), ct);
            await Task.Delay(TimeSpan.FromSeconds(12), ct);
        }
        finally { Interlocked.Decrement(ref Ocupados); }
    }

    public static async Task<int> Testar()
    {
        var p = new Pedido(Guid.NewGuid(), Guid.NewGuid(), "Bia",
            new DateTimeOffset(2030, 1, 5, 12, 0, 0, TimeSpan.Zero));
        Console.WriteLine($"oficina={p.Oficina}");
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(58) };
        http.DefaultRequestHeaders.Add("X-Pausa", "1");
        using var r = await http.PostAsJsonAsync(Amostra.Entrada + "/agendamentos", p);
        Console.WriteLine($"primeira={(int)r.StatusCode}");
        using var novo = new HttpClient { Timeout = TimeSpan.FromSeconds(6) };
        var outra = await Amostra.Enviar(novo, p, "controle");
        if (outra != ("azul", 200)) return 25;
        if ((int)r.StatusCode == 502) return 24;
        return (int)r.StatusCode == 201 && await r.Content.ReadFromJsonAsync<Pedido>() == p ? 0 : 25;
    }
}
