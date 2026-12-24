using System.Collections.Concurrent;

public class Cota(Modo modo)
{
    readonly ConcurrentDictionary<string, SemaphoreSlim> empresas = new();
    readonly SemaphoreSlim global = new(2, 2);

    public async Task<IResult> Usar(string empresa, Func<CancellationToken,Task<IResult>> tarefa,
        CancellationToken ct)
    {
        if (!modo.Assistido) return Results.StatusCode(503);
        var local = empresas.GetOrAdd(empresa, _ => new(1, 1));
        if (!await local.WaitAsync(0, ct)) return Results.StatusCode(429);
        try
        {
            if (!await Medidas.Medir("fila", () => global.WaitAsync(100, ct))) return Results.StatusCode(429);
            try { return await Medidas.Medir("inferência", () => Espera.Tentar(tarefa, ct)); }
            finally { global.Release(); }
        }
        finally { local.Release(); }
    }
}
