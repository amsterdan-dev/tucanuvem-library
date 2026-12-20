static partial class Conector
{
    static async Task<int?> Andamento(int id, string parceiro = "padaria")
    {
        await using var db = await Abrir();
        await using var cmd = new NpgsqlCommand(
            "SELECT progresso FROM pedidos WHERE id=$1 AND parceiro=$2", db);
        cmd.Parameters.AddWithValue(id);
        cmd.Parameters.AddWithValue(parceiro);
        return (int?)await cmd.ExecuteScalarAsync();
    }

    static async Task<bool> Avancar(int id, int progresso, int geracao, bool ignorar = false)
    {
        await using var db = await Abrir();
        const string sql = """
            UPDATE pedidos SET progresso=$2,
                resultado=CASE WHEN $2=100 THEN $5 ELSE NULL END
            WHERE id=$1 AND caixa=7 AND progresso < $2
                AND $2 IN (50,100) AND (geracao=$3 OR $4)
            """;
        await using var cmd = new NpgsqlCommand(sql, db);
        cmd.Parameters.AddWithValue(id);
        cmd.Parameters.AddWithValue(progresso);
        cmd.Parameters.AddWithValue(geracao);
        cmd.Parameters.AddWithValue(ignorar);
        cmd.Parameters.AddWithValue(string.Join("\n", Diario.Where(v => v.Confirmada)
            .Select(v => $"{v.Id},{v.Centavos}")));
        return await cmd.ExecuteNonQueryAsync() == 1;
    }

    static void Acompanhar(WebApplication app, bool antecipar = false)
    {
        app.MapGet("/resultados/{id:int}", async (int id) =>
        {
            await using var db = await Abrir();
            const string sql = "SELECT resultado FROM pedidos WHERE id=$1 AND parceiro='padaria'";
            await using var cmd = new NpgsqlCommand(sql, db);
            cmd.Parameters.AddWithValue(id);
            return await cmd.ExecuteScalarAsync() is string csv
                ? Results.Text(csv, "text/csv") : Results.NotFound();
        });
        app.MapGet("/operacoes/{id:int}", async (int id, HttpResponse resposta) =>
        {
            int? feito = await Andamento(id);
            if (feito is null) return Results.NotFound();
            if (feito < 100) resposta.Headers.RetryAfter = "2";
            return Results.Ok(new { percentual = feito, pronto = antecipar || feito == 100 });
        });
    }

    public static async Task Aula10(bool erro, string[] args)
    {
        await Preparar();
        await using var app = Servidor();
        Solicitar(app);
        Acompanhar(app, erro);
        using var http = await Cliente(app);
        http.DefaultRequestHeaders.Add("Idempotency-Key", "manha");
        using var r = await http.PostAsJsonAsync("/exportacoes", new Pedido(7));
        var url = r.Headers.Location!;
        int id = (await r.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();
        if (r.StatusCode != HttpStatusCode.Accepted || url?.OriginalString != $"/operacoes/{id}")
            throw new Exception("endereço de acompanhamento");
        foreach (int n in new[] { 0, 50, 100 })
        {
            if (n > 0 && !await Avancar(id, n, 0)) throw new Exception("transição");
            using var leitura = await http.GetAsync(url);
            if (leitura.StatusCode != HttpStatusCode.OK ||
                (n < 100 ? leitura.Headers.RetryAfter?.Delta != TimeSpan.FromSeconds(2)
                         : leitura.Headers.Contains("Retry-After")))
                throw new Exception("contrato da consulta");
            var estado = await leitura.Content.ReadFromJsonAsync<JsonElement>();
            Console.WriteLine(estado);
            using var arquivo = await http.GetAsync($"/resultados/{id}");
            Console.WriteLine($"estado do arquivo={(int)arquivo.StatusCode}");
            if (n == 100 ? arquivo.StatusCode != HttpStatusCode.OK ||
                           arquivo.Content.Headers.ContentType?.MediaType != "text/csv" ||
                           await arquivo.Content.ReadAsStringAsync() != "1,500\n3,210\n4,80"
                         : arquivo.StatusCode != HttpStatusCode.NotFound) throw new Exception("arquivo");
            Exigir(estado.GetProperty("pronto").GetBoolean() == (n == 100) &&
                   estado.GetProperty("percentual").GetInt32() == n, "conclusão antecipada");
        }
        if (await Avancar(id, 50, 0) || await Andamento(id, "outra") != null)
            throw new Exception("recuo ou exposição");
        int alheio = (await Guardar("outra", "manha", 7))!.Value;
        if (!await Avancar(alheio, 100, 0)) throw new Exception("preparação");
        foreach (var rota in new[] { "operacoes", "resultados" })
        {
            using var alheia = await http.GetAsync($"/{rota}/{alheio}");
            if (alheia.StatusCode != HttpStatusCode.NotFound) throw new Exception("outra loja");
        }
    }
}
