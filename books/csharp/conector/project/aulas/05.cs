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
        app.MapGet("/ciclo", () => Results.Ok(new Pagina([], "/ciclo")));
        using var http = await Cliente(app);
        async Task<List<int>> Percorrer(string? url)
        {
            using var prazo = new CancellationTokenSource(TimeSpan.FromSeconds(10));
            var vistas = new HashSet<string>(StringComparer.Ordinal);
            List<int> resultado = [];
            while (url is not null)
            {
                if (!vistas.Add(url)) throw new InvalidDataException("ciclo");
                var pagina = (await http.GetFromJsonAsync<Pagina>(url, prazo.Token))!;
                resultado.AddRange(pagina.Itens);
                url = pagina.Proxima;
                if (resultado.Count > Diario.Length) throw new InvalidDataException("itens demais");
            }
            return resultado;
        }
        try { await Percorrer("/ciclo"); throw new Exception("não detectou o ciclo"); }
        catch (InvalidDataException e) when (e.Message == "ciclo") {}
        foreach (var consulta in new[] { "limite=0", "limite=51", "limite=2&minuto=610", "limite=2&id=3" })
        {
            using var ruim = await http.GetAsync("/v1/vendas?confirmada=true&" + consulta);
            if (ruim.StatusCode != HttpStatusCode.BadRequest) throw new Exception("limite ou posição");
        }
        if (!(await Percorrer("/v1/vendas?limite=50&confirmada=false")).SequenceEqual([2]))
            throw new Exception("filtro");
        var ids = await Percorrer("/v1/vendas?limite=2&confirmada=true");
        Console.WriteLine($"vendas={string.Join(',', ids)}");
        Exigir(ids.SequenceEqual([1, 3, 4]), "empate perdido");
    }
}
