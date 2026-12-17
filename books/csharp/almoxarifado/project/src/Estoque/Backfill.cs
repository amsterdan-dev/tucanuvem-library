using Microsoft.EntityFrameworkCore;

static class Backfill
{
    public static async Task Run(string connection)
    {
        var options = new DbContextOptionsBuilder<Inventory>().UseNpgsql(connection).Options;
        await using var db = new Inventory(options);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(60));
        const int size = 5;
        const string pending = "PENDENTE";
        int total = 0;
        while (true)
        {
            var changed = await db.Database.ExecuteSqlAsync($"""
                WITH batch AS (
                    SELECT id FROM parts WHERE shelf IS NULL
                    ORDER BY id LIMIT {size} FOR UPDATE SKIP LOCKED
                )
                UPDATE parts AS p SET shelf = {pending}
                FROM batch AS b WHERE p.id = b.id AND p.shelf IS NULL
                """, timeout.Token);
            if (changed == 0) break;
            Console.WriteLine($"Lote={changed}");
            total += changed;
        }
        var remaining = await db.Database.SqlQuery<int>($"""
            SELECT count(*)::integer AS "Value" FROM parts WHERE shelf IS NULL
            """).SingleAsync(timeout.Token);
        Console.WriteLine($"Preenchidas={total} pendentes de conversão={remaining}");
        if (remaining != 0)
            throw new Exception("Ainda há valores nulos. Confira bloqueios e repita.");
    }
}
