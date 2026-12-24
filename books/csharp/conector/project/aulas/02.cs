static partial class Conector
{
    record Venda(int Id, int Minuto, int Centavos, bool Confirmada);
    static readonly Venda[] Diario = [
        new(1, 600, 500, true), new(2, 605, 300, false),
        new(3, 610, 210, true), new(4, 610, 80, true)
    ];

    static void VersaoUm(WebApplication app, bool inventar = false,
        bool renomear = false, bool misturar = false)
    {
        app.MapGet(Rota, (int id) =>
        {
            if (id != 7 && !inventar)
                return Results.Problem(statusCode: 404, title: "Fechamento indisponível");
            int total = Diario.Where(x => misturar || x.Confirmada).Sum(x => x.Centavos);
            if (renomear) return Results.Ok(new { id, total });
            return Results.Ok(new { id, totalCentavos = total });
        });
    }

    public static async Task Aula02(bool erro, string[] args)
    {
        await using var app = Servidor();
        VersaoUm(app, inventar: erro);
        using var http = await Cliente(app);
        var certo = await http.GetFromJsonAsync<JsonElement>("/v1/relatorios/7");
        if (certo.GetProperty("id").GetInt32() != 7 || certo.GetProperty("totalCentavos").GetInt32() != 790) throw new Exception("caixa");
        using var falta = await http.GetAsync("/v1/relatorios/8");
        Console.WriteLine($"caixa={certo} ausente={(int)falta.StatusCode}");
        Exigir(falta.StatusCode == HttpStatusCode.NotFound &&
               falta.Content.Headers.ContentType?.MediaType == "application/problem+json",
               "ausência virou sucesso");
    }
}
