using System.Text.Json;

public record Aceite(Guid Documento, Guid Chave);
public record Recibo(Guid Id, string Empresa, int Ficha, int Revisao, Guid Documento,
    Guid Chave, string Autor, DateTimeOffset Em, int Total);
public record Evento(Guid Id, string Empresa, int Ficha, int Revisao,
    string Autor, DateTimeOffset Em, string Acao);

public static class Aprovar
{
    public static async Task<IResult> Decidir(int id, Aceite aceite, ResmaDb db, Sessao s,
        Relogio tempo, Action? depoisDeGravar = null)
    {
        if (aceite.Chave == Guid.Empty) return Results.BadRequest();
        await using var tx = await db.Database.BeginTransactionAsync();
        var autor = s.Pessoa.Id;
        var pessoas = await db.Users.FromSqlInterpolated(
            $"SELECT * FROM \"AspNetUsers\" WHERE \"Id\" = {autor} FOR UPDATE")
            .AsNoTracking().ToListAsync();
        if (!pessoas.Any(u => u.Empresa == s.Empresa && u.Vende)) return Results.StatusCode(403);
        var linhas = await db.Fichas.FromSqlInterpolated(
            $"SELECT * FROM \"Fichas\" WHERE \"Empresa\" = {s.Empresa} AND \"Id\" = {id} FOR UPDATE")
            .ToListAsync();
        var f = linhas.SingleOrDefault();
        if (f == null) return Results.NotFound();
        var anterior = await db.Set<Recibo>().SingleOrDefaultAsync(r =>
            r.Empresa == s.Empresa && r.Autor == autor && r.Chave == aceite.Chave);
        if (anterior != null)
            return anterior.Ficha == id && anterior.Documento == aceite.Documento
                ? Results.Ok(anterior) : Results.Conflict();
        if (f.Aprovada) return Results.Conflict();
        var doc = await db.Set<Documento>().SingleOrDefaultAsync(d => d.Empresa == s.Empresa &&
            d.Ficha == id && d.Id == aceite.Documento);
        if (doc == null) return Results.NotFound();
        var agora = tempo.Agora;
        var foto = Revisar.Montar(f, agora);
        if (foto == null) return Results.UnprocessableEntity();
        if (doc.Revisao != f.Revisao || doc.Corpo != JsonSerializer.Serialize(foto))
            return Results.Conflict(new { aviso = "Refaça a revisão.", atual = foto.Conta.Total });
        var recibo = new Recibo(Guid.NewGuid(), s.Empresa, id, f.Revisao, doc.Id,
            aceite.Chave, autor, agora.ToUniversalTime(), foto.Conta.Total);
        db.Add(recibo);
        await db.SaveChangesAsync();
        depoisDeGravar?.Invoke();
        db.Add(Historico.Registrar(s, id, f.Revisao, "Aprovação"));
        f.Aprovada = true;
        f.Revisao++;
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return Results.Created($"/orcamentos/{id}/historico", recibo);
    }
}
