static partial class Esteira
{
    sealed class LeituraPendente : TextReader
    {
        public TaskCompletionSource Iniciou { get; } =
            new(TaskCreationOptions.RunContinuationsAsynchronously);

        public override async ValueTask<string?> ReadLineAsync(CancellationToken token)
        {
            Iniciou.TrySetResult();
            await Task.Delay(TimeSpan.FromSeconds(2), token);
            return null;
        }
    }

    static async Task CancelarDuranteLeitura()
    {
        using var arquivo = new LeituraPendente();
        using var pedido = new CancellationTokenSource();
        await using var itens = Fluxo(arquivo).GetAsyncEnumerator(pedido.Token);
        Task<bool> leitura = itens.MoveNextAsync().AsTask();
        await arquivo.Iniciou.Task.WaitAsync(TimeSpan.FromSeconds(2));
        pedido.Cancel();
        try { await leitura; }
        catch (OperationCanceledException e) when (e.CancellationToken == pedido.Token)
        {
            Console.WriteLine("leitura pendente cancelada");
            return;
        }
        throw new Exception("leitura pendente ignorou o cancelamento");
    }

    public static async Task Aula08(bool erro, string[] args)
    {
        using var pedido = new CancellationTokenSource();
        using var arquivo = new StringReader(string.Join('\n', Gerar(10)));
        int lidas = 0;
        bool interrompeu = false;
        try
        {
            var token = erro ? CancellationToken.None : pedido.Token;
            await foreach (var item in Fluxo(arquivo).WithCancellation(token))
            {
                if (++lidas == 3) pedido.Cancel();
            }
        }
        catch (OperationCanceledException e) when (e.CancellationToken == pedido.Token)
        {
            interrompeu = true;
        }
        Console.WriteLine($"cancelado={interrompeu} lidas={lidas}");
        Exigir(interrompeu && lidas == 3, "cancelamento ignorado");
        await CancelarDuranteLeitura();
    }
}
