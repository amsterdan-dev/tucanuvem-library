using System.Data;
using Microsoft.EntityFrameworkCore;
using Npgsql;

static class Isolation
{
    public static async Task Run(string connection)
    {
        var options = new DbContextOptionsBuilder<Inventory>().UseNpgsql(connection).Options;
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(45));
        foreach (var level in new[] { IsolationLevel.ReadCommitted, IsolationLevel.RepeatableRead })
            await Compare(options, level, timeout.Token);
    }

    private static async Task Compare(DbContextOptions<Inventory> options,
        IsolationLevel level, CancellationToken ct)
    {
        await using var other = new Inventory(options);
        var item = new Part { Code = $"ISO-{Guid.NewGuid():N}", Balance = 2 };
        other.Add(item);
        await other.SaveChangesAsync(ct);
        var key = Guid.NewGuid();
        var retries = 0;
        for (int attempt = 1; ; attempt++)
        {
            try
            {
                await using var db = new Inventory(options);
                await using var tx = await db.Database.BeginTransactionAsync(level, ct);
                var row = db.Parts.Where(p => p.Id == item.Id);
                var before = await row.Select(p => p.Balance).SingleAsync(ct);
                if (attempt == 1)
                {
                    var ok = await new StockLedger(other)
                        .Withdraw(item.Id, new Order(Guid.NewGuid(), 1), ct);
                    if (!ok) throw new Exception("Falhou a retirada concorrente.");
                }
                var after = await row.Select(p => p.Balance).SingleAsync(ct);
                Console.WriteLine($"{level} tentativa={attempt} leu {before} e {after}");
                var sameSnapshot = level == IsolationLevel.RepeatableRead && attempt == 1;
                if (before != (attempt == 1 ? 2 : 1) || after != (sameSnapshot ? 2 : 1))
                    throw new Exception("Visibilidade inesperada.");
                var affected = await row.Where(p => p.Balance > 0)
                    .ExecuteUpdateAsync(s => s.SetProperty(p => p.Balance, p => p.Balance - 1), ct);
                if (affected != 1) throw new Exception("Saldo insuficiente.");
                db.Add(new Withdrawal { Operation = key, PartId = item.Id, Quantity = 1 });
                await db.SaveChangesAsync(ct);
                await tx.CommitAsync(ct);
                break;
            }
            catch (Exception e) when (attempt < 3 &&
                e.GetBaseException() is PostgresException { SqlState: "40001" })
            {
                retries++;
                Console.WriteLine("40001 — recomeçando a transação");
                await Task.Delay(Random.Shared.Next(20, 80) * attempt, ct);
            }
        }
        var result = await other.Parts.Where(p => p.Id == item.Id)
            .Select(p => new { p.Balance, Count = p.Withdrawals.Count,
                HasKey = p.Withdrawals.Any(w => w.Operation == key),
                Total = p.Withdrawals.Sum(w => w.Quantity) }).SingleAsync(ct);
        if (result.Balance != 0 || result.Count != 2 || result.Total != 2 || !result.HasKey ||
            retries != (level == IsolationLevel.ReadCommitted ? 0 : 1))
            throw new Exception("Saldo, histórico ou repetições incorretos.");
        Console.WriteLine($"{level} repetições={retries} saldo=0 saídas=2");
    }
}
