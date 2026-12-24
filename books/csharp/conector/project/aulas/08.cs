static partial class Conector
{
    record Pedido(int Caixa);
    static async Task<NpgsqlConnection> Abrir()
    {
        var db = new NpgsqlConnection(Environment.GetEnvironmentVariable("PG"));
        await db.OpenAsync();
        return db;
    }

    static async Task Preparar()
    {
        await using var db = await Abrir();
        const string sql = """
            CREATE TABLE IF NOT EXISTS pedidos (
                id integer GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
                parceiro text NOT NULL, chave text NOT NULL, caixa integer NOT NULL,
                progresso int NOT NULL DEFAULT 0, geracao int NOT NULL DEFAULT 0,
                ate timestamptz, UNIQUE(parceiro,chave));
            ALTER TABLE pedidos ADD COLUMN IF NOT EXISTS resultado text;
            ALTER TABLE pedidos ADD COLUMN IF NOT EXISTS corpo_aviso bytea;
            ALTER TABLE pedidos ADD COLUMN IF NOT EXISTS avisado boolean NOT NULL DEFAULT false;
            TRUNCATE pedidos RESTART IDENTITY
            """;
        await using var cmd = new NpgsqlCommand(sql, db);
        await cmd.ExecuteNonQueryAsync();
    }

    static async Task<int?> Guardar(string parceiro, string chave, int caixa, bool confundir = false)
    {
        await using var db = await Abrir();
        const string sql = """
            INSERT INTO pedidos(parceiro,chave,caixa) VALUES ($1,$2,$3)
            ON CONFLICT (parceiro,chave) DO UPDATE SET chave=excluded.chave
            WHERE pedidos.caixa=excluded.caixa OR $4 RETURNING id
            """;
        await using var cmd = new NpgsqlCommand(sql, db);
        cmd.Parameters.AddWithValue(parceiro);
        cmd.Parameters.AddWithValue(chave);
        cmd.Parameters.AddWithValue(caixa);
        cmd.Parameters.AddWithValue(confundir);
        return (int?)await cmd.ExecuteScalarAsync();
    }

    static void Solicitar(WebApplication app, bool confundir = false)
    {
        app.MapPost("/exportacoes", async (Pedido pedido, HttpRequest req) =>
        {
            string chave = req.Headers["Idempotency-Key"].ToString();
            if (chave.Length is < 1 or > 80 || chave.Any(c => !char.IsAsciiLetterOrDigit(c)))
                return Results.BadRequest();
            if (pedido.Caixa is < 1 or > 99) return Results.BadRequest();
            var id = await Guardar("padaria", chave, pedido.Caixa, confundir);
            return id is int n ? Results.Accepted($"/operacoes/{n}", new { id = n })
                               : Results.Conflict();
        });
    }

    public static async Task Aula08(bool erro, string[] args)
    {
        await Preparar();
        await using var app = Servidor();
        Solicitar(app, erro);
        using var http = await Cliente(app);
        http.DefaultRequestHeaders.Add("Idempotency-Key", "turno7");
        var par = await Task.WhenAll(http.PostAsJsonAsync("/exportacoes", new Pedido(7)),
                                     http.PostAsJsonAsync("/exportacoes", new Pedido(7)));
        using var a = par[0];
        using var b = par[1];
        if (a.StatusCode != HttpStatusCode.Accepted || b.StatusCode != HttpStatusCode.Accepted ||
            a.Headers.Location is null || a.Headers.Location != b.Headers.Location)
            throw new Exception("repetição");
        int id = (await a.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();
        int repetido = (await b.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();
        if (id != repetido || a.Headers.Location.OriginalString != $"/operacoes/{id}")
            throw new Exception("identificadores divergentes");
        using var outro = await http.PostAsJsonAsync("/exportacoes", new Pedido(8));
        Console.WriteLine($"recibo={a.Headers.Location} conflito={(int)outro.StatusCode}");
        Exigir(outro.StatusCode == HttpStatusCode.Conflict, "chave ambígua");
    }
}
