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
        app.MapGet("/migracao", () => "Na v1, totalCentavos é o inteiro 790. Na v2, valor.unidadesMenores é o texto decimal \"790\" e valor.moeda é BRL. Os dois indicam 790 centavos. Leia os dígitos com BigInt, sem passar por Number.");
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
        if (new[] { "Deprecation", "Sunset", "Link" }.Any(nome => novo.Headers.Contains(nome)) ||
            velho.Headers.GetValues("Deprecation").Single() != "@1798761600" ||
            velho.Headers.GetValues("Sunset").Single() != "Thu, 01 Jul 2027 00:00:00 GMT" ||
            velho.Headers.GetValues("Link").Single() != "</migracao>; rel=\"deprecation\"" ||
            !(await http.GetStringAsync("/migracao")).Contains("valor.unidadesMenores"))
            throw new Exception("aviso ausente, deslocado ou incorreto");
        Console.WriteLine($"antigo={(int)velho.StatusCode} sunset={velho.Headers.GetValues("Sunset").Single()}");
        Exigir(velho.StatusCode == HttpStatusCode.OK && velho.Headers.Contains("Deprecation"),
               "retirada precoce");
        await ConferirPares(app.Urls.Single());
    }
}
