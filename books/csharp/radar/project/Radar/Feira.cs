using System.Diagnostics;
using System.Net;

static class Feira
{
    static readonly Dictionary<string, (int Preco, int Frete, int Ms)> Vitrine = new()
    {
        ["Norte"] = (3400, 900, 300),
        ["Sul"] = (3800, 200, 180),
        ["Leste"] = (4100, 0, 60)
    };

    public static async Task<int> Medir(Func<HttpClient, Task<Oferta[]>> consultar, int pico,
        Func<CancellationToken, Task>? reunir = null)
    {
        var diario = new Diario();
        var builder = WebApplication.CreateBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.ConfigureKestrel(k => k.Listen(IPAddress.Loopback, 0));
        await using var app = builder.Build();

        app.MapGet("/ofertas/{loja}", async Task<IResult> (string loja, CancellationToken ct) =>
        {
            if (!Vitrine.TryGetValue(loja, out var dado)) return Results.NotFound();
            diario.Entrar(loja);
            try
            {
                if (reunir != null)
                {
                    try { await reunir(ct); }
                    catch (TimeoutException) { return Results.Conflict(); }
                }
                await Task.Delay(dado.Ms, ct);
                return Results.Ok(new Oferta(loja, dado.Preco, dado.Frete));
            }
            finally { diario.Sair(); }
        });

        await app.StartAsync();
        try
        {
            using var cliente = new HttpClient(new SocketsHttpHandler { UseProxy = false })
            {
                BaseAddress = new Uri(app.Urls.Single()),
                Timeout = TimeSpan.FromSeconds(12)
            };
            var inicio = Stopwatch.GetTimestamp();
            var ofertas = await consultar(cliente);
            Console.WriteLine($"consulta={Stopwatch.GetElapsedTime(inicio).TotalMilliseconds:F1} ms");
            if (!diario.Conferir(pico)) return 15;
            return Cotacao.Escolher(ofertas);
        }
        finally { await app.StopAsync(); }
    }
}
