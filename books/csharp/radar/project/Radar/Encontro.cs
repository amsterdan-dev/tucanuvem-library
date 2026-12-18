using System.Net;

sealed class Encontro
{
    readonly TaskCompletionSource abrir = new(
        TaskCreationOptions.RunContinuationsAsynchronously);
    int chegadas;

    async Task Aguardar(CancellationToken ct)
    {
        if (Interlocked.Increment(ref chegadas) == 3)
            abrir.TrySetResult();
        await abrir.Task.WaitAsync(TimeSpan.FromSeconds(4), ct);
    }

    static Task<Oferta[]> Juntas(HttpClient cliente)
    {
        Task<Oferta>[] pedidos = Cotacao.Lojas
            .Select(loja => Cotacao.Ler(cliente, loja))
            .ToArray();
        return Task.WhenAll(pedidos);
    }

    public static async Task<int> Provar(bool emFila)
    {
        var encontro = new Encontro();
        Func<HttpClient, Task<Oferta[]>> consultar = emFila ? Cotacao.EmFila : Juntas;
        try
        {
            return await Feira.Medir(consultar, 3, encontro.Aguardar);
        }
        catch (HttpRequestException erro) when (erro.StatusCode == HttpStatusCode.Conflict)
        {
            Console.Error.WriteLine($"Encontro incompleto: {encontro.chegadas}/3 (409)");
            return 17;
        }
    }
}
