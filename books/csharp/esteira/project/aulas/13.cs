static partial class Esteira
{
    static async Task Transportar<T>(Func<ChannelWriter<T>, CancellationToken, Task> produzir,
        Func<T, CancellationToken, Task> consumir, CancellationToken token, bool abandonar = false)
    {
        using var parar = CancellationTokenSource.CreateLinkedTokenSource(token);
        var fila = Fila<T>(2);
        async Task Enviar()
        {
            Exception? causa = null;
            try { await produzir(fila.Writer, parar.Token); }
            catch (Exception e) { causa = e; throw; }
            finally { fila.Writer.TryComplete(causa); }
        }
        async Task Receber()
        {
            try
            {
                await foreach (var item in fila.Reader.ReadAllAsync(parar.Token))
                {
                    parar.Token.ThrowIfCancellationRequested();
                    await consumir(item, parar.Token);
                }
            }
            catch
            {
                if (!abandonar) parar.Cancel();
                throw;
            }
        }
        await Task.WhenAll(Enviar(), Receber());
    }

    public static async Task Aula13(bool erro, string[] args)
    {
        using var resgate = new CancellationTokenSource(TimeSpan.FromSeconds(2));
        bool saiu = false, destinoFalhou = false;
        async Task Fonte(ChannelWriter<int> canal, CancellationToken token)
        {
            try { for (int i = 1; i <= 20; i++) await canal.WriteAsync(i, token); }
            finally { saiu = true; }
        }
        try
        {
            await Transportar<int>(Fonte, (_, _) => throw new IOException("disco cheio"),
                                   resgate.Token, erro);
        }
        catch (IOException e) when (e.Message == "disco cheio") { destinoFalhou = true; }
        Console.WriteLine($"encerrou={saiu} resgate={resgate.IsCancellationRequested}");
        Exigir(saiu && destinoFalhou && !resgate.IsCancellationRequested, "produtor abandonado");
    }
}
