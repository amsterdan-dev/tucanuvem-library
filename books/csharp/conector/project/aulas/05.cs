static partial class Conector
{
    record Pagina(int[] Itens, string? Proxima);
    static void Listar(WebApplication app, bool pular = false)
    {
        app.MapGet("/v1/vendas", (int limite, bool confirmada, int? minuto, int? id) =>
        {
            if (limite is < 1 or > 50 || minuto.HasValue != id.HasValue)
                return Results.Problem(statusCode: 400, title: "Limite ou posição inválida");
            var fatia = Diario.Where(v => v.Confirmada == confirmada)
                .Where(v => minuto is null || v.Minuto > minuto ||
                            (!pular && v.Minuto == minuto && v.Id > id))
                .OrderBy(v => v.Minuto).ThenBy(v => v.Id).Take(limite + 1).ToArray();
            var visiveis = fatia.Take(limite).ToArray();
            string? proxima = null;
            if (fatia.Length > limite)
            {
                var fim = visiveis[^1];
                proxima = $"/v1/vendas?limite={limite}&confirmada={confirmada}&minuto={fim.Minuto}&id={fim.Id}";
            }
            return Results.Ok(new Pagina(visiveis.Select(v => v.Id).ToArray(), proxima));
        });
    }

    public static async Task Aula05(bool erro, string[] args)
    {
        await using var app = Servidor();
        Listar(app, erro);
        using var http = await Cliente(app);
        List<int> ids = [];
        string? url = "/v1/vendas?limite=2&confirmada=true";
        while (url is not null)
        {
            var pagina = (await http.GetFromJsonAsync<Pagina>(url))!;
            ids.AddRange(pagina.Itens);
            url = pagina.Proxima;
            if (ids.Count > Diario.Length) throw new Exception("ciclo");
        }
        using var ruim = await http.GetAsync("/v1/vendas?limite=0&confirmada=true");
        if (ruim.StatusCode != HttpStatusCode.BadRequest) throw new Exception("limite");
        Console.WriteLine($"vendas={string.Join(',', ids)}");
        Exigir(ids.SequenceEqual([1, 3, 4]), "empate perdido");
    }
}
