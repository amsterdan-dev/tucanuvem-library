using Fluxo;

public sealed class Corretor : IAsyncDisposable
{
    public Fila Fila { get; private set; }
    private Corretor(Fila fila) => Fila = fila;

    public static async Task<Corretor> Criar(CancellationToken ct) =>
        new(await Fila.Conectar($"teste-{Guid.NewGuid():N}", ct));

    public async Task Reabrir(CancellationToken ct)
    {
        var nome = Fila.Nome;
        await Fila.DisposeAsync();
        Fila = await Fila.Conectar(nome, ct);
    }

    public async Task<Entrega> Esperar(CancellationToken ct, string? nome = null)
    {
        using var prazo = CancellationTokenSource.CreateLinkedTokenSource(ct);
        prazo.CancelAfter(TimeSpan.FromSeconds(8));
        while (true)
        {
            var entrega = await Fila.Obter(nome ?? Fila.Nome, prazo.Token);
            if (entrega is not null) return entrega;
            await Task.Delay(50, prazo.Token);
        }
    }

    public async ValueTask DisposeAsync()
    {
        try { await Fila.ExcluirTeste(CancellationToken.None); }
        finally { await Fila.DisposeAsync(); }
    }
}
