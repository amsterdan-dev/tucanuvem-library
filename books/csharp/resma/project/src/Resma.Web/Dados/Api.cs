public static class Api
{
    static bool Desatualizada(Ficha f, HttpRequest pedido) =>
        f.Aprovada || pedido.Headers.ContainsKey("If-Match") &&
            pedido.Headers.IfMatch.ToString() != $"\"{f.Revisao}\"";

    public static void Mapear(WebApplication app)
    {
        app.MapGet("/catalogo", async (Sessao s, ResmaDb db, string comprador, string q,
            int? gramas, string? unidade, string? modo, Cota cota, CancellationToken ct) =>
        {
            if (q.Trim().Length is < 1 or > 160) return Results.BadRequest();
            var lista = BuscaTextual.Elegiveis(s.Empresa, comprador, 1, gramas, unidade);
            if (modo is not ("vetor" or "ambas") ||
                lista.Length == 0 || BuscaTextual.PareceCodigo(q))
                return Results.Ok(BuscaTextual.Buscar(lista, q));
            return await cota.Usar(s.Empresa, async t =>
                Results.Ok(await Indice.Buscar(db, s.Empresa, lista, q, modo, t)), ct);
        });
        app.MapPost("/orcamentos/{id:int}/respostas", async (int id, ResmaDb db, HttpRequest pedido, Sessao s,
            Relogio tempo, Responder redator, Cota cota, CancellationToken ct) =>
        {
            var f = await db.Fichas.FindAsync(s.Empresa, id);
            if (f == null) return Results.NotFound();
            if (Desatualizada(f, pedido)) return Results.StatusCode(412);
            async Task<IResult> Resposta(CancellationToken token)
            {
                var c = await redator.Entrega(s.Empresa, f.Ler().Bairro, tempo.Hoje, token);
                if (!await db.Fichas.AsNoTracking().AnyAsync(x =>
                    x.Empresa == s.Empresa && x.Id == id && x.Revisao == f.Revisao, token))
                    return Results.StatusCode(412);
                return Results.Ok(new { f.Revisao, c.Disponivel, c.Usada, c.Aviso });
            }
            return await cota.Usar(s.Empresa, Resposta, ct);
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
        app.MapPost("/orcamentos/{id:int}/sugestoes", async (int id, ResmaDb db, HttpRequest pedido,
            Sessao s, Separador leitor, Cota cota, CancellationToken ct) =>
        {
            var f = await Medidas.Medir("ficha", () => db.Fichas.FindAsync(s.Empresa, id).AsTask());
            if (f == null) return Results.NotFound();
            if (Desatualizada(f, pedido)) return Results.StatusCode(412);
            object? resultado = null;
            var estado = await cota.Usar(s.Empresa, async t =>
            {
                resultado = await leitor.Ler(f.Ler().Mensagens, t);
                return Results.Ok();
            }, ct);
            if (resultado == null) return estado;
            await using var tx = await db.Database.BeginTransactionAsync(ct);
            var linhas = await db.Fichas.FromSqlInterpolated(
                $"SELECT * FROM \"Fichas\" WHERE \"Empresa\" = {s.Empresa} AND \"Id\" = {id} FOR UPDATE")
                .AsNoTracking().ToListAsync(ct);
            var atual = linhas.SingleOrDefault();
            if (atual == null || atual.Aprovada || atual.Revisao != f.Revisao)
                return Results.StatusCode(412);
            db.Add(Historico.Registrar(s, id, f.Revisao, "Sugestão qwen3:0.6b / itens-v1 " + leitor.Resumo));
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            return Results.Ok(new { f.Revisao, resultado });
        });
    }
}
