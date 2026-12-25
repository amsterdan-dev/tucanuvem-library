public static class Historico
{
    public static Evento Registrar(Sessao s, int id, int revisao, string acao) =>
        new(Guid.NewGuid(), s.Empresa, id, revisao, s.Pessoa.Id, DateTimeOffset.UtcNow, acao);

    public static async Task<IResult> Ler(int id, ResmaDb db, Sessao s)
    {
        if (!await db.Fichas.AnyAsync(f => f.Empresa == s.Empresa && f.Id == id))
            return Results.NotFound();
        var eventos = await db.Set<Evento>().Where(e => e.Empresa == s.Empresa && e.Ficha == id)
            .OrderBy(e => e.Revisao).ThenBy(e => e.Em)
            .Select(e => new { e.Id, e.Empresa, e.Ficha, e.Revisao, e.Autor, e.Em, e.Acao,
                nome = db.Users.Where(u => u.Empresa == s.Empresa && u.Id == e.Autor)
                    .Select(u => u.UserName).FirstOrDefault() })
            .ToArrayAsync();
        var recibo = await db.Set<Recibo>().SingleOrDefaultAsync(r => r.Empresa == s.Empresa && r.Ficha == id);
        return Results.Ok(new { eventos, recibo });
    }
}
