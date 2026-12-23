static class Routes
{
    public static void MapTickets(this WebApplication app)
    {
        var group = app.MapGroup("/chamados");
        group.MapGet("/", (int? after, int? limit, string? priority, Actions service, HttpContext ctx, CancellationToken ct) =>
            service.List(after, limit, priority, ctx.Request.Query, ct))
            .Produces<Page>().ProducesProblem(400);
        group.MapGet("/{id:int}", (int id, Actions service, HttpContext ctx) =>
            service.Get(id, ctx))
            .Produces<Ticket>().Produces(304).ProducesProblem(400).ProducesProblem(404).ProducesProblem(412);
        group.MapPost("/", (Edit edit, Actions service, HttpContext ctx) =>
            service.Create(edit, ctx))
            .AddEndpointFilter<TraceEndpoint>()
            .Produces<Ticket>(201).ProducesProblem(400).ProducesProblem(409)
            .ProducesProblem(415).ProducesProblem(422);
        group.MapPut("/{id:int}", (int id, Edit edit, Actions service, HttpContext ctx) =>
            service.Replace(id, edit, ctx))
            .Produces(204).ProducesProblem(400).ProducesProblem(404).ProducesProblem(409)
            .ProducesProblem(412).ProducesProblem(415).ProducesProblem(422).ProducesProblem(428);
        group.MapPost("/{id:int}/encerramento", (int id, Actions service, CancellationToken ct) =>
            service.Close(id, ct))
            .RequireAuthorization("encerrar")
            .Produces(204).ProducesProblem(401).ProducesProblem(403).ProducesProblem(404);
    }
}
