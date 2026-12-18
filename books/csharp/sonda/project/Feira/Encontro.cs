using System.Collections.Concurrent;

static class Encontro
{
    private sealed class Par
    {
        public int Chegadas;
        public TaskCompletionSource Pronto = new(TaskCreationOptions.RunContinuationsAsynchronously);
    }

    public static void Mapear(WebApplication app)
    {
        var pares = new ConcurrentDictionary<Guid, Par>();
        app.MapGet("/transporte", async (HttpContext ctx, Guid? grupo) =>
        {
            if (grupo is Guid chave)
            {
                var par = pares.GetOrAdd(chave, _ => new());
                if (Interlocked.Increment(ref par.Chegadas) == 2)
                    par.Pronto.TrySetResult();
                try
                {
                    await par.Pronto.Task.WaitAsync(TimeSpan.FromSeconds(5), ctx.RequestAborted);
                }
                catch (TimeoutException) { return Results.StatusCode(409); }
                finally { pares.TryRemove(chave, out _); }
            }
            return Results.Ok(new
            {
                conexao = ctx.Connection.Id,
                protocolo = ctx.Request.Protocol,
                pedido = ctx.TraceIdentifier
            });
        });
    }
}
