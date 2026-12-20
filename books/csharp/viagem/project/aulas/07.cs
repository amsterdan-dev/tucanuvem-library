using System.Net.Http.Headers;

static partial class Viagem
{
    static TimeSpan? Proxima(int n, RetryConditionHeaderValue? aviso,
                             DateTimeOffset agora, TimeSpan restante)
    {
        var local = TimeSpan.FromMilliseconds(30 * n);
        var pedido = aviso?.Delta ?? (aviso?.Date - agora) ?? TimeSpan.Zero;
        var espera = pedido > local ? pedido : local;
        return espera < restante ? espera : null;
    }

    static async Task<int> Tentar(HttpClient http, string caminho, bool erro,
                                  CancellationToken chamada = default)
    {
        var relogio = TimeProvider.System;
        var inicio = relogio.GetTimestamp();
        var total = TimeSpan.FromSeconds(6);
        using var prazo = CancellationTokenSource.CreateLinkedTokenSource(chamada);
        prazo.CancelAfter(total);
        for (int n = 1; ; n++)
        {
            TimeSpan atraso;
            using (var r = await http.PutAsync(caminho, null, prazo.Token))
            {
                prazo.Token.ThrowIfCancellationRequested();
                int status = (int)r.StatusCode;
                if (n == 3 || r.IsSuccessStatusCode || (!erro && status != 503)) return status;
                var espera = Proxima(n, r.Headers.RetryAfter, relogio.GetUtcNow(),
                                     total - relogio.GetElapsedTime(inicio));
                if (espera is null) return status;
                atraso = espera.Value;
            }
            await Task.Delay(atraso, prazo.Token);
        }
    }

    public static async Task Aula07(bool erro, string[] args)
    {
        int falhas = 0, recusas = 0, parada = 0;
        await using var app = Servidor();
        app.MapPut("/transitoria", () => Results.StatusCode(++falhas == 1 ? 503 : 200));
        app.MapPut("/recusa", () => { recusas++; return Results.Conflict(); });
        app.MapPut("/parada", () => { parada++; return Results.StatusCode(503); });
        int adiadas = 0, interrompidas = 0;
        using var passageira = new CancellationTokenSource();
        app.MapPut("/amanha", (HttpResponse r) =>
        {
            adiadas++;
            r.Headers.RetryAfter = "10";
            return Results.StatusCode(503);
        });
        app.MapPut("/desistencia", () =>
        {
            interrompidas++;
            passageira.Cancel();
            return Results.StatusCode(503);
        });
        using var http = await Cliente(app);
        int a = await Tentar(http, "/transitoria", erro);
        int b = await Tentar(http, "/recusa", erro);
        int c = await Tentar(http, "/parada", erro);
        int d = await Tentar(http, "/amanha", erro);
        try
        {
            await Tentar(http, "/desistencia", erro, passageira.Token);
            throw new Exception("desistência ignorada");
        }
        catch (OperationCanceledException) when (passageira.IsCancellationRequested) {}
        var agora = DateTimeOffset.UnixEpoch;
        var aviso = new RetryConditionHeaderValue(agora.AddSeconds(2));
        Exigir(Proxima(1, aviso, agora, TimeSpan.FromSeconds(3)) == TimeSpan.FromSeconds(2) &&
               Proxima(1, aviso, agora, TimeSpan.FromSeconds(2)) is null &&
               Proxima(2, aviso, agora.AddSeconds(3), TimeSpan.FromSeconds(1)) == TimeSpan.FromMilliseconds(60),
               "data de retorno");
        Console.WriteLine($"adiadas={adiadas} interrompidas={interrompidas}");
        Exigir(d == 503 && adiadas == 1 && interrompidas == 1, "orçamento ignorado");
        Console.WriteLine($"chamadas={falhas}/{recusas}/{parada}");
        Exigir(a == 200 && b == 409 && c == 503 && falhas == 2 && recusas == 1 && parada == 3,
               "tentativas sem critério");
    }
}
