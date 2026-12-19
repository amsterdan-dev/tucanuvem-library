using Npgsql;

public sealed class Deposito(Banco banco, Objetos objetos)
{
    // Ponto de ensaio interno. O contrato HTTP não controla esta opção.
    public bool SimularInterrupcao { get; set; }

    public async Task<IResult> Enviar(Recibo r, HttpContext ctx)
    {
        if (!r.Aceitavel()) return Results.UnprocessableEntity();
        var dona = ctx.User.Identity!.Name!;
        await using var c = await banco.Fonte.OpenConnectionAsync();
        await using var tx = await c.BeginTransactionAsync(System.Data.IsolationLevel.ReadCommitted);
        await using (var trava = new NpgsqlCommand("SELECT pg_advisory_xact_lock(hashtext($1))", c))
        {
            trava.Parameters.AddWithValue(dona);
            await trava.ExecuteNonQueryAsync();
        }
        await using (var total = new NpgsqlCommand("SELECT count(*) FROM documentos WHERE dona=$1", c))
        {
            total.Parameters.AddWithValue(dona);
            if ((long)(await total.ExecuteScalarAsync())! >= 2) return Results.Conflict();
        }
        var id = Guid.NewGuid();
        await Banco.Registrar(c, id, dona, r.Titulo);
        await using (var evento = new NpgsqlCommand(
            "INSERT INTO trilha(id,pessoa,acao) VALUES ($1,$2,'aceito')", c))
        {
            evento.Parameters.AddWithValue(id);
            evento.Parameters.AddWithValue(dona);
            await evento.ExecuteNonQueryAsync();
        }
        await objetos.Gravar(id, r.Texto);
        if (SimularInterrupcao)
        {
            await tx.RollbackAsync();
            await objetos.Remover(id);
            return Results.StatusCode(503);
        }
        await tx.CommitAsync();
        return Results.Created($"/documentos/{id}", id);
    }
}
