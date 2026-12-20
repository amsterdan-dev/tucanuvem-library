using Microsoft.EntityFrameworkCore;

sealed record Shelf(string Label);
record Placement(string? Label);

static class Location
{
    public static void MapLocation(this WebApplication app)
    {
        app.MapGet("/pecas/{id:int}/local", Read);
        app.MapPut("/pecas/{id:int}/local", Assign);
    }

    private static async Task<IResult> Read(int id, Inventory db, CancellationToken ct)
    {
        var item = await db.Parts.AsNoTracking().SingleOrDefaultAsync(p => p.Id == id, ct);
        return item is null ? Results.NotFound()
            : Results.Ok(new Placement(item.Shelf.Label));
    }

    private static async Task<IResult> Assign(int id, Placement input, Inventory db, CancellationToken ct)
    {
        var label = input.Label?.Trim().ToUpperInvariant();
        if (label is not { Length: > 0 and <= 24 } || label.Contains('\0') || label == "PENDENTE")
            return Results.BadRequest();
        var shelf = new Shelf(label);
        var changed = await db.Parts.Where(p => p.Id == id)
            .ExecuteUpdateAsync(s => s.SetProperty(p => p.Shelf, shelf), ct);
        return changed == 0 ? Results.NotFound() : Results.NoContent();
    }
}
