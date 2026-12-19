static partial class Viagem
{
    static async Task<int> Tentar(HttpClient http, string caminho, bool erro)
    {
        using var prazo = new CancellationTokenSource(TimeSpan.FromSeconds(6));
        for (int n = 1; ; n++)
        {
            using var r = await http.PutAsync(caminho, null, prazo.Token);
            int status = (int)r.StatusCode;
            if (n == 3 || r.IsSuccessStatusCode || (!erro && status != 503)) return status;
            await Task.Delay(TimeSpan.FromMilliseconds(30 * n), prazo.Token);
        }
    }

    public static async Task Aula07(bool erro, string[] args)
    {
        int falhas = 0, recusas = 0, parada = 0;
        await using var app = Servidor();
        app.MapPut("/transitoria", () => Results.StatusCode(++falhas == 1 ? 503 : 200));
        app.MapPut("/recusa", () => { recusas++; return Results.Conflict(); });
        app.MapPut("/parada", () => { parada++; return Results.StatusCode(503); });
        using var http = await Cliente(app);
        int a = await Tentar(http, "/transitoria", erro);
        int b = await Tentar(http, "/recusa", erro);
        int c = await Tentar(http, "/parada", erro);
        Console.WriteLine($"chamadas={falhas}/{recusas}/{parada}");
        Exigir(a == 200 && b == 409 && c == 503 && falhas == 2 && recusas == 1 && parada == 3,
               "tentativas sem critério");
    }
}
