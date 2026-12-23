using Microsoft.EntityFrameworkCore;

static class Loading
{
    public static async Task Run(string connection)
    {
        var counter = new Counter();
        var options = new DbContextOptionsBuilder<Inventory>()
            .UseNpgsql(connection).AddInterceptors(counter).Options;
        await using var db = new Inventory(options);
        await using var tx = await db.Database.BeginTransactionAsync();
        var part = new Part { Code = $"REL-{Guid.NewGuid():N}", Balance = 0 };
        foreach (var n in new[] { 2, 3, 4 })
            part.Withdrawals.Add(new Withdrawal { Quantity = n, Operation = Guid.NewGuid() });
        db.Add(part);
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        var root = db.Parts.Where(p => p.Id == part.Id);
        var start = counter.Reads;
        var tracked = await root.SingleAsync();
        var collection = db.Entry(tracked).Collection(p => p.Withdrawals);
        if (collection.IsLoaded || tracked.Withdrawals.Count != 0) throw new Exception("Já carregada");
        await collection.LoadAsync();
        Check("explícita", tracked, counter.Reads - start, 2);
        if (!ReferenceEquals(tracked, await db.Parts.FindAsync(part.Id)))
            throw new Exception("Identidade divergente");

        var graph = root.AsNoTracking().Include(p => p.Withdrawals);
        start = counter.Reads;
        Check("única", await graph.AsSingleQuery().SingleAsync(), counter.Reads - start, 1);
        start = counter.Reads;
        Check("dividida", await graph.AsSplitQuery().SingleAsync(), counter.Reads - start, 2);

        var filtered = root.Include(p => p.Withdrawals.Where(w => w.Quantity > 2));
        var reused = await filtered.SingleAsync();
        var fresh = await filtered.AsNoTracking().SingleAsync();
        Console.WriteLine($"Filtro com rastreamento={reused.Withdrawals.Count} sem={fresh.Withdrawals.Count}");
        if (!reused.Withdrawals.Select(w => w.Quantity).Order().SequenceEqual([2, 3, 4]) ||
            !fresh.Withdrawals.Select(w => w.Quantity).Order().SequenceEqual([3, 4]))
            throw new Exception("Confira o estado do contexto");
        await tx.RollbackAsync();
    }

    private static void Check(string mode, Part part, int reads, int expected)
    {
        var total = part.Withdrawals.Sum(w => w.Quantity);
        if (reads != expected || total != 9 || part.Withdrawals.Count != 3)
            throw new Exception($"Falha na leitura {mode}");
        Console.WriteLine($"{mode} comandos={reads} total={total}");
    }
}
