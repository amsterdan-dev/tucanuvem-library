static partial class Conector
{
    static void Anunciar(WebApplication app, bool cortar = false)
    {
        var marco = new DateTimeOffset(2027, 1, 1, 0, 0, 0, TimeSpan.Zero);
        app.Use(async (contexto, seguir) =>
        {
            if (contexto.Request.Path.StartsWithSegments("/v1"))
            {
                var h = contexto.Response.Headers;
                h["Deprecation"] = $"@{marco.ToUnixTimeSeconds()}";
                h["Sunset"] = marco.AddMonths(6).ToString("R", CultureInfo.InvariantCulture);
                h["Link"] = "</migracao>; rel=\"deprecation\"";
                if (cortar) { contexto.Response.StatusCode = 410; return; }
            }
            await seguir();
        });
        app.MapGet("/migracao", () => "No lugar de totalCentavos use valor.unidadesMenores em BRL.");
    }

    public static async Task Aula07(bool erro, string[] args)
    {
        await using var app = Servidor();
        Anunciar(app, erro);
        VersaoUm(app);
        VersaoDois(app, 790);
        using var http = await Cliente(app);
        using var velho = await http.GetAsync("/v1/relatorios/7");
        using var novo = await http.GetAsync("/v2/relatorios/7");
        if (novo.Headers.Contains("Sunset") || !velho.Headers.Contains("Link"))
            throw new Exception("aviso deslocado");
        Console.WriteLine($"antigo={(int)velho.StatusCode} sunset={velho.Headers.GetValues("Sunset").Single()}");
        Exigir(velho.StatusCode == HttpStatusCode.OK && velho.Headers.Contains("Deprecation"),
               "retirada precoce");
        await ConferirPares(app.Urls.Single());
    }
}
