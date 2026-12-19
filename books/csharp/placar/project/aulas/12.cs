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

    public static async Task Aula12(bool erro, string[] args)
    {
        await Preparar();
        await using var app = Servidor();
        app.MapGet("/geral", async (HttpContext ctx) =>
        {
            try
            {
                using var inacessivel = await Conexao("127.0.0.1", 1);
                return Results.Ok(await Quadro(inacessivel.GetDatabase(), "{areia}:geral"));
            }
            catch (RedisConnectionException)
            {
                if (erro) return Results.StatusCode(503);
                ctx.Response.Headers["X-Fonte"] = "mesa";
                return Results.Ok(await Oficial());
            }
        });
        using var http = await Cliente(app);
        using var r = await http.GetAsync("/geral");
        Console.WriteLine($"HTTP={(int)r.StatusCode}");
        Exigir(r.IsSuccessStatusCode && r.Headers.GetValues("X-Fonte").Single() == "mesa" &&
            (await r.Content.ReadFromJsonAsync<Linha[]>())!.SequenceEqual(Esperado), "indisponibilidade total");
    }
}
