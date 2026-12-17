using Microsoft.EntityFrameworkCore;

record Line(int Id, string Code, int Balance, long Issued);

static class Report
{
    public static IQueryable<Line> Query(Inventory db, int after, int limit) =>
        db.Parts.Where(p => p.Id > after).OrderBy(p => p.Id).Take(limit)
            .Select(p => new Line(p.Id, p.Code, p.Balance,
                p.Withdrawals.Sum(w => (long)w.Quantity)));

    public static async Task<IResult> List(Inventory db, int? after, int? limit, CancellationToken ct)
    {
        if (after < 0 || limit is < 1 or > 100) return Results.BadRequest();
        return Results.Ok(await Query(db, after ?? 0, limit ?? 20).ToListAsync(ct));
    }
}
