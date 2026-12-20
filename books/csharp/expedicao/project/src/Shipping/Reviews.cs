using System.Collections.Concurrent;

namespace Shipping;

public record Review(string Owner, string Note);

public sealed class ChecksLog
{
    public ConcurrentDictionary<int, Review> Items { get; } = new()
    {
        [1] = new("bia", "Portão azul"),
        [2] = new("caio", "Entregar na portaria")
    };
    public ConcurrentDictionary<int, string> Confirmed { get; } = new();
}

public static class Reviews
{
    public static void MapReviews(this WebApplication app)
    {
        var group = app.MapGroup("/conferencias/{id:int}")
            .RequireAuthorization()
            .DisableCookieRedirect();
        group.AddEndpointFilter(async (ctx, next) =>
        {
            var http = ctx.HttpContext;
            var log = http.RequestServices.GetRequiredService<ChecksLog>();
            var id = int.Parse((string)http.Request.RouteValues["id"]!);
            if (!log.Items.TryGetValue(id, out var review) ||
                review.Owner != http.User.Identity?.Name)
                return Results.NotFound();
            return await next(ctx);
        });

        group.MapGet("", (int id, ChecksLog log) => Results.Ok(new { log.Items[id].Note }));
        group.MapPut("", (int id, ChecksLog log, HttpContext http) =>
        {
            if (http.Request.Headers["X-Confirm"] != "yes") return Results.BadRequest();
            log.Confirmed[id] = http.User.Identity!.Name!;
            return Results.NoContent();
        });
    }
}
