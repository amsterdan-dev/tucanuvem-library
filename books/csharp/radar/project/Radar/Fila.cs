using System.Threading.Channels;

static class Fila
{
    public static async Task<int> Drenar(bool perder)
    {
        var canal = Channel.CreateBounded<int>(new BoundedChannelOptions(2)
        {
            FullMode = BoundedChannelFullMode.Wait,
            SingleWriter = true,
            SingleReader = true
        });
        var entrada = canal.Writer;
        var saida = canal.Reader;
        using var prazo = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        var ct = prazo.Token;
        await entrada.WriteAsync(1, ct);
        await entrada.WriteAsync(2, ct);

        bool imediato = entrada.TryWrite(3);
        if (imediato) return 31;
        Task? pendente = perder ? null : entrada.WriteAsync(3, ct).AsTask();
        bool espera = pendente is { IsCompleted: false };
        Console.WriteLine($"imediato={imediato} espera={espera}");

        var lidos = new List<int> { await saida.ReadAsync(ct) };
        if (pendente != null) await pendente;
        if (!entrada.TryComplete()) return 31;
        bool terminouCedo = saida.Completion.IsCompleted;
        await foreach (int id in saida.ReadAllAsync(ct))
            lidos.Add(id);
        await saida.Completion.WaitAsync(ct);
        Console.WriteLine($"drenados={string.Join(",", lidos)} fim={saida.Completion.IsCompletedSuccessfully}");
        if (terminouCedo || espera == perder) return 31;
        if (lidos.SequenceEqual([1, 2, 3])) return 0;
        return lidos.SequenceEqual([1, 2]) ? 30 : 31;
    }
}
