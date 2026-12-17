using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using System.Data.Common;

sealed class Counter : DbCommandInterceptor
{
    public int Reads { get; private set; }

    public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
        DbCommand command, CommandEventData data, InterceptionResult<DbDataReader> result,
        CancellationToken cancellationToken = default)
    {
        Reads++;
        return base.ReaderExecutingAsync(command, data, result, cancellationToken);
    }
}

static class Measure
{
    private static async Task<List<Line>> Slow(Inventory db, int after, int limit)
    {
        var parts = await db.Parts.AsNoTracking().Where(p => p.Id > after)
            .OrderBy(p => p.Id).Take(limit).ToListAsync();
        var lines = new List<Line>();
        foreach (var part in parts)
        {
            var qty = await db.Withdrawals.Where(w => w.PartId == part.Id)
                .SumAsync(w => (long)w.Quantity);
            lines.Add(new Line(part.Id, part.Code, part.Balance, qty));
        }
        return lines;
    }

    public static async Task Run(string connection)
    {
        var count = new Counter();
        var options = new DbContextOptionsBuilder<Inventory>()
            .UseNpgsql(connection).AddInterceptors(count).Options;
        await using var db = new Inventory(options);
        await using var tx = await db.Database.BeginTransactionAsync();
        var batch = Guid.NewGuid().ToString("N");
        var parts = Enumerable.Range(1, 100).Select(i => new Part
        {
            Code = $"MED-{batch}{i:D3}", Balance = 1
        }).ToArray();
        db.Parts.AddRange(parts);
        await db.SaveChangesAsync();
        foreach (var p in parts)
            db.Withdrawals.Add(new Withdrawal
            {
                PartId = p.Id, Operation = Guid.NewGuid(), Quantity = 2
            });
        await db.SaveChangesAsync();
        var after = parts.Min(p => p.Id) - 1;
        db.ChangeTracker.Clear();

        Console.WriteLine(Report.Query(db, after, 1).ToQueryString());
        foreach (var n in new[] { 1, 100 })
        {
            var before = count.Reads;
            var slow = await Slow(db, after, n);
            var cost = count.Reads - before;
            before = count.Reads;
            var fast = await Report.Query(db, after, n).ToListAsync();
            var actual = count.Reads - before;
            Console.WriteLine($"Linhas={n} laço={cost} projeção={actual}");
            if (fast.Count != n || !slow.SequenceEqual(fast) ||
                fast.Any(x => x.Issued != 2 || !x.Code.StartsWith($"MED-{batch}")))
                throw new Exception("Confira a amostra e o conteúdo das linhas.");
            if (cost != n + 1 || actual != 1)
                throw new Exception("A quantidade de comandos mudou.");
        }
        await tx.RollbackAsync();
    }
}
