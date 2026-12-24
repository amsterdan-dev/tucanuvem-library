static partial class Conector
{
    static void VersaoDois(WebApplication app, long total, bool arredondar = false)
    {
        app.MapGet("/v2/relatorios/{id}", (int id) =>
        {
            if (id != 7) return Results.NotFound();
            long valor = arredondar ? (long)(double)total : total;
            return Results.Ok(new { id, valor = new {
                unidadesMenores = valor.ToString(CultureInfo.InvariantCulture), moeda = "BRL"
            }});
        });
    }

    static async Task ConferirPares(string url)
    {
        var dupla = await Task.WhenAll(Executar("caixa", url), Executar("node", url));
        Console.WriteLine($"Go={dupla[0]} TypeScript={dupla[1]}");
        if (dupla.Any(x => x != (0, "BRL 790"))) throw new Exception("migração alterou o caixa");
    }

    public static async Task Aula06(bool erro, string[] args)
    {
        await using var app = Servidor();
        VersaoUm(app);
        VersaoDois(app, Diario.Where(v => v.Confirmada).Sum(v => (long)v.Centavos));
        using var http = await Cliente(app);
        await ConferirPares(app.Urls.Single());
        await using var grande = Servidor();
        VersaoDois(grande, 9_007_199_254_740_993L, erro);
        using var limite = await Cliente(grande);
        var leitura = await Executar("node", grande.Urls.Single());
        Console.WriteLine($"extra={leitura}");
        if (leitura.Codigo != 0 || (erro && leitura.Saida != "BRL 9007199254740992"))
            throw new Exception("resposta inesperada no teste de precisão");
        Exigir(leitura == (0, "BRL 9007199254740993"), "precisão perdida");
    }
}
