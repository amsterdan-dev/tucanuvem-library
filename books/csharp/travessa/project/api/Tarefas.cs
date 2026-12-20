using Npgsql;

static class Tarefas
{
    public static async Task<IResult> Criar(Entrada e, HttpContext http, NpgsqlDataSource db, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(e.Nome) || e.Nome.Length > 90 ||
            string.IsNullOrWhiteSpace(e.Categoria) || e.Categoria.Length > 40) return Results.BadRequest();
        var valores = http.Request.Headers["Idempotency-Key"];
        if (valores.Count > 1) return TypedResults.BadRequest();
        string chave = valores.ToString();
        if (valores.Count == 1 &&
            (string.IsNullOrWhiteSpace(chave) || chave.Length > 80 || chave.Contains(',')))
            return TypedResults.BadRequest();
        await using var c=await db.OpenConnectionAsync(ct);
        await using var tx=await c.BeginTransactionAsync(ct);
        if(chave.Length>0)
        {
            await using var trava=new NpgsqlCommand("SELECT pg_advisory_xact_lock(hashtextextended($1,0))",c,tx);
            trava.Parameters.AddWithValue(chave);
            await trava.ExecuteNonQueryAsync(ct);
            await using var anterior=new NpgsqlCommand("SELECT id,nome,categoria FROM patio.recibos WHERE chave=$1",c,tx);
            anterior.Parameters.AddWithValue(chave);
            await using var r=await anterior.ExecuteReaderAsync(ct);
            if(await r.ReadAsync(ct))
            {
                if(r.GetString(1)!=e.Nome.Trim() || r.GetString(2)!=e.Categoria.Trim()) return Results.Conflict();
                return Results.Ok(new {id=r.GetInt32(0)});
            }
        }
        await using var cmd = new NpgsqlCommand("""
            WITH c AS (
              INSERT INTO patio.categorias(nome) VALUES ($1)
              ON CONFLICT(nome) DO UPDATE SET nome=excluded.nome RETURNING id
            )
            INSERT INTO patio.itens(nome,categoria) SELECT $2,id FROM c RETURNING id
            """, c, tx);
        cmd.Parameters.AddWithValue(e.Categoria.Trim());
        cmd.Parameters.AddWithValue(e.Nome.Trim());
        int id = (int)(await cmd.ExecuteScalarAsync(ct))!;
        if(chave.Length>0)
        {
            await using var guardar=new NpgsqlCommand("INSERT INTO patio.recibos VALUES ($1,$2,$3,$4)",c,tx);
            guardar.Parameters.AddWithValue(chave);
            guardar.Parameters.AddWithValue(id);
            guardar.Parameters.AddWithValue(e.Nome.Trim());
            guardar.Parameters.AddWithValue(e.Categoria.Trim());
            await guardar.ExecuteNonQueryAsync(ct);
        }
        await tx.CommitAsync(ct);
        if(http.Request.Headers["X-Atrasar-Recibo"]=="sim") await Task.Delay(1200);
        return Results.Json(new { id }, statusCode:201);
    }
}
