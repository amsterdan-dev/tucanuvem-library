static class Desistencia
{
    static TaskCompletionSource Sinal() =>
        new(TaskCreationOptions.RunContinuationsAsynchronously);

    public static Task<int> Executar(string modo)
    {
        var entrou = Sinal();
        var terminou = Sinal();
        var limpar = Sinal();
        int ativos = 0, canceladas = 0;
        return Bancada.Rodar(app =>
        {
            app.MapGet("/espera", async (CancellationToken abortado) =>
            {
                Interlocked.Increment(ref ativos);
                entrou.TrySetResult();
                try
                {
                    await limpar.Task.WaitAsync(abortado);
                }
                catch (OperationCanceledException) when (abortado.IsCancellationRequested)
                {
                    Interlocked.Increment(ref canceladas);
                }
                finally
                {
                    Interlocked.Decrement(ref ativos);
                    terminou.TrySetResult();
                }
                return Results.NoContent();
            });
        }, async cliente =>
        {
            using var usuario = new CancellationTokenSource();
            using var prazo = new CancellationTokenSource();
            using var grupo = CancellationTokenSource.CreateLinkedTokenSource(
                usuario.Token, prazo.Token);
            var tokenHttp = modo == "local" ? CancellationToken.None : grupo.Token;
            var pedido = cliente.GetAsync("/espera", tokenHttp);
            try
            {
                await entrou.Task.WaitAsync(TimeSpan.FromSeconds(5));
                if (modo == "prazo") prazo.CancelAfter(TimeSpan.FromMilliseconds(100));
                else usuario.Cancel();
                try
                {
                    await pedido.WaitAsync(grupo.Token);
                    return 22;
                }
                catch (OperationCanceledException) when (grupo.IsCancellationRequested)
                {
                    bool saiu = usuario.IsCancellationRequested;
                    bool venceu = prazo.IsCancellationRequested;
                    Console.WriteLine($"usuario={saiu} prazo={venceu}");
                    Console.WriteLine((saiu, venceu) switch
                    {
                        (true, false) => "desistência",
                        (false, true) => "prazo",
                        _ => "causa indeterminada"
                    });
                }
                if (modo != "local") await terminou.Task.WaitAsync(TimeSpan.FromSeconds(5));
                Console.WriteLine($"origem ativa={ativos} canceladas={canceladas}");
                return ativos == 0 && canceladas == 1 ? 0 : 21;
            }
            finally
            {
                limpar.TrySetResult();
                try { using var resposta = await pedido; }
                catch (OperationCanceledException) when (tokenHttp.IsCancellationRequested) { }
                Console.WriteLine($"limpeza ativos={ativos}");
            }
        });
    }
}
