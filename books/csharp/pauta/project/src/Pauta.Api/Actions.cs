public sealed class Actions
{
    private readonly ITickets db;
    private readonly Rules rules;

    internal Actions(ITickets db, Rules rules) => (this.db, this.rules) = (db, rules);

    public async Task<IResult> List(int? after, int? limit, string? priority, IQueryCollection query, CancellationToken ct)
    {
        bool Invalid(string name) => query.TryGetValue(name, out var values)
            && (values.Count != 1 || string.IsNullOrWhiteSpace(values[0]));

        if (Invalid("after") || Invalid("limit") || Invalid("priority")
            || after < 0 || limit is < 1 or > 50 || priority is not (null or "normal" or "urgente"))
            return Results.Problem(statusCode: 400, title: "Parâmetros de página inválidos.");

        return TypedResults.Ok(await db.List(after ?? 0, limit ?? 10, priority, ct));
    }

    public async Task<IResult> Get(int id, HttpContext ctx) =>
        await db.Find(id, ctx.RequestAborted) is { } snapshot ? Versioning.Read(ctx, snapshot) : Missing();

    private static IResult Missing() =>
        Results.Problem(statusCode: 404, title: "Chamado inexistente.",
            extensions: new Dictionary<string, object?> { ["code"] = "chamado_ausente" });

    public async Task<IResult> Create(Edit edit, HttpContext ctx)
    {
        if (rules.Check(edit) is { } error) return error;
        Guid? key = null;
        if (ctx.Request.Headers.TryGetValue("Idempotency-Key", out var raw))
        {
            if (!Guid.TryParseExact(raw.ToString(), "D", out var parsed) || parsed == Guid.Empty)
                return Results.Problem(statusCode: 400, title: "Chave inválida.");
            key = parsed;
        }
        var saved = await db.Create(edit, key, ctx.RequestAborted);
        if (saved is null)
            return Results.Problem(statusCode: 409, title: "Chave usada com outro pedido.");
        return TypedResults.Created($"/chamados/{saved.Id}", saved);
    }

    public async Task<IResult> Replace(int id, Edit edit, HttpContext ctx)
    {
        if (rules.Check(edit) is { } error) return error;
        if (Versioning.Require(ctx, out var expected) is { } failure) return failure;
        return Outcome(await db.Replace(id, edit, expected, ctx.RequestAborted));
    }

    public async Task<IResult> Close(int id, CancellationToken ct) =>
        Outcome(await db.Close(id, ct));

    private static IResult Outcome(int status) => status switch
    {
        204 => TypedResults.NoContent(),
        404 => Missing(),
        412 => Results.Problem(statusCode: 412, title: "Releia o chamado antes de editar."),
        409 => Results.Problem(statusCode: 409, title: "Chamado encerrado."),
        _ => throw new InvalidOperationException("Resultado inesperado.")
    };
}
