using StackExchange.Redis;

static partial class Placar
{
    static async Task<Linha[]> Oficial()
    {
        await using var db = await Abrir();
        await using var cmd = Comando(db, """
            WITH totais AS (SELECT equipe,sum(delta)::int AS pontos FROM diario GROUP BY equipe)
            SELECT equipe,pontos,rank() OVER(ORDER BY pontos DESC)
            FROM totais ORDER BY pontos DESC,equipe COLLATE "C"
            """);
        await using var r = await cmd.ExecuteReaderAsync();
        var linhas = new List<Linha>();
        while (await r.ReadAsync()) linhas.Add(new(r.GetString(0), r.GetInt32(1), r.GetInt64(2)));
        return linhas.ToArray();
    }

    static async Task<(Linha[] Linhas, string Fonte)> Consultar(Func<Task<Linha[]>> ler)
    {
        try
        {
            var linhas = await ler();
            if (linhas.Length != 0) return (linhas, "painel");
        }
        catch (RedisConnectionException) { }
        return (await Oficial(), "mesa");
    }

    public static async Task Aula12(bool erro, string[] args)
    {
        await Preparar();
        await using var app = Servidor();
        using var rede = await Conexao();
        var db = rede.GetDatabase();
        const string chave = "{areia}:ensaio-ausente";
        await db.KeyDeleteAsync(chave);
        app.MapGet("/geral", async (HttpContext ctx, bool queda = true) =>
        {
            var resultado = await Consultar(async () =>
            {
                if (!queda) return await Quadro(db, chave);
                using var inacessivel = await Conexao("127.0.0.1", 1);
                return await Quadro(inacessivel.GetDatabase(), chave);
            });
            if (queda && erro) return Results.StatusCode(503);
            ctx.Response.Headers["X-Fonte"] = resultado.Fonte;
            return Results.Ok(resultado.Linhas);
        });
        using var http = await Cliente(app);
        async Task Conferir(string fonte)
        {
            using var consulta = await http.GetAsync("/geral?queda=false");
            if (consulta.StatusCode != HttpStatusCode.OK ||
                consulta.Headers.GetValues("X-Fonte").Single() != fonte ||
                !(await consulta.Content.ReadFromJsonAsync<Linha[]>())!.SequenceEqual(Esperado))
                throw new Exception("origem ou dados");
            Console.WriteLine($"X-Fonte={fonte}");
        }
        await Conferir("mesa");
        await Montar(db, chave, Esperado);
        await Conferir("painel");
        using var r = await http.GetAsync("/geral");
        Console.WriteLine($"HTTP={(int)r.StatusCode}");
        if (erro && r.StatusCode != HttpStatusCode.ServiceUnavailable)
            throw new Exception($"esperava a falha HTTP 503 e recebi {(int)r.StatusCode}");
        Exigir(r.StatusCode == HttpStatusCode.OK && r.Headers.GetValues("X-Fonte").Single() == "mesa" &&
            (await r.Content.ReadFromJsonAsync<Linha[]>())!.SequenceEqual(Esperado), "indisponibilidade total");
        Console.WriteLine("X-Fonte=" + r.Headers.GetValues("X-Fonte").Single());
    }
}
