public static class Api
{
    public static void Mapear(WebApplication app)
    {
        app.MapGet("/catalogo", async (Sessao s, ResmaDb db, string comprador, string q,
            int? gramas, string? unidade, string? modo, Cota cota, CancellationToken ct) =>
        {
            if (q.Trim().Length is < 1 or > 160) return Results.BadRequest();
            var lista = BuscaTextual.Elegiveis(s.Empresa, comprador, 1, gramas, unidade);
            if (modo is not ("vetor" or "ambas") ||
                lista.Any(x => x.Codigo.Equals(q.Trim(), StringComparison.OrdinalIgnoreCase)))
                return Results.Ok(BuscaTextual.Buscar(lista, q));
            return await cota.Usar(s.Empresa, async t =>
                Results.Ok(await Indice.Buscar(db, s.Empresa, lista, q, modo, t)), ct);
        });
        app.MapPost("/orcamentos/{id:int}/respostas", async (int id, ResmaDb db, Sessao s,
            Relogio tempo, Responder redator, Cota cota, CancellationToken ct) =>
        {
            var f = await db.Fichas.FindAsync(s.Empresa, id);
            if (f == null) return Results.NotFound();
            return await cota.Usar(s.Empresa, async t =>
                Results.Ok(await redator.Entrega(s.Empresa, f.Ler().Bairro, tempo.Hoje, t)), ct);
        });
        app.MapGet("/orcamentos/{id:int}/historico", Historico.Ler);
        app.MapPost("/orcamentos/{id:int}/revisoes", Revisar.Criar);
        app.MapPost("/orcamentos/{id:int}/aprovacoes", (int id, Aceite aceite, ResmaDb db,
            Sessao s, Relogio tempo) => Aprovar.Decidir(id, aceite, db, s, tempo));
        app.MapPost("/orcamentos", async (ResmaDb db, Sessao s, Pedido p, int numero) =>
            Results.StatusCode(await Edicao.Salvar(db, s, numero, p, null)));
        app.MapPut("/orcamentos/{id:int}", async (int id, ResmaDb db, Sessao s, Pedido p, HttpContext c) =>
        {
            var tag = c.Request.Headers.IfMatch.ToString();
            if (tag.Length == 0) return Results.StatusCode(428);
            if (!int.TryParse(tag.Trim('"'), out int v) || tag != $"\"{v}\"" || v < 1)
                return Results.BadRequest();
            return Results.StatusCode(await Edicao.Salvar(db, s, id, p, v));
        });
        app.MapGet("/orcamentos/{id:int}", async (int id, ResmaDb db, Sessao s, HttpContext c) =>
        {
            var f = await db.Fichas.FindAsync(s.Empresa, id);
            if (f == null) return Results.NotFound();
            c.Response.Headers.ETag = $"\"{f.Revisao}\"";
            return Results.Ok(f);
        });
        app.MapPost("/orcamentos/{id:int}/sugestoes", async (int id, ResmaDb db,
            Sessao s, Separador leitor, Cota cota, CancellationToken ct) =>
        {
            var f = await Medidas.Medir("ficha", () => db.Fichas.FindAsync(s.Empresa, id).AsTask());
            if (f == null) return Results.NotFound();
            object? resultado = null;
            var estado = await cota.Usar(s.Empresa, async t =>
            {
                resultado = await leitor.Ler(string.Join("\n", f.Ler().Mensagens), t);
                return Results.Ok();
            }, ct);
            if (resultado == null) return estado;
            if (!await db.Fichas.AsNoTracking().AnyAsync(x =>
                x.Empresa == s.Empresa && x.Id == id && x.Revisao == f.Revisao, ct))
                return Results.StatusCode(412);
            db.Add(Historico.Registrar(s, id, f.Revisao, "Sugestão qwen3:0.6b / itens-v1 " + leitor.Resumo));
            await db.SaveChangesAsync(ct);
            return Results.Ok(new { f.Revisao, resultado });
        });
    }
}
