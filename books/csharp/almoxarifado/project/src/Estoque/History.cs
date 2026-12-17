using Microsoft.EntityFrameworkCore;

record Entry(int Id, int Quantity, Guid Operation);
record Slice(Entry[] Items, int? Next);

static class History
{
    public static async Task<IResult> Read(int id, int? after, int? limit,
        Inventory db, CancellationToken ct)
    {
        if (id <= 0 || after < 0 || limit is < 1 or > 100) return Results.BadRequest();
        var size = limit ?? 20;
        var cursor = after ?? 0;
        var rows = await db.Withdrawals
            .Where(w => w.PartId == id && w.Id > cursor)
            .OrderBy(w => w.Id)
            .Select(w => new Entry(w.Id, w.Quantity, w.Operation))
            .Take(size + 1).ToArrayAsync(ct);
        return Results.Ok(new Slice(rows.Take(size).ToArray(),
            rows.Length > size ? rows[size - 1].Id : null));
    }
}
