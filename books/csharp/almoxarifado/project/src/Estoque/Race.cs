using Microsoft.EntityFrameworkCore;

static class Race
{
    public static async Task Run(IServiceProvider services, bool direct)
    {
        await using var setup = services.CreateAsyncScope();
        var seed = setup.ServiceProvider.GetRequiredService<Inventory>();
        var part = new Part { Code = $"LAB-{Guid.NewGuid():N}", Balance = 1 };
        seed.Parts.Add(part);
        await seed.SaveChangesAsync();

        await using var left = services.CreateAsyncScope();
        await using var right = services.CreateAsyncScope();
        var a = left.ServiceProvider.GetRequiredService<Inventory>();
        var b = right.ServiceProvider.GetRequiredService<Inventory>();
        await a.Database.OpenConnectionAsync();
        await b.Database.OpenConnectionAsync();
        var pidA = await Session(a);
        var pidB = await Session(b);
        if (pidA == pidB) throw new Exception("Esperava duas conexões.");

        var reads = await Task.WhenAll(
            a.Parts.SingleAsync(p => p.Id == part.Id),
            b.Parts.SingleAsync(p => p.Id == part.Id));
        if (reads.Any(p => p.Balance != 1)) throw new Exception("Saldo inicial inesperado.");
        Console.WriteLine($"Sessões {pidA} e {pidB} leram 1. Peça {part.Id}.");

        var lia = new Order(Guid.NewGuid(), 1);
        var mauro = new Order(Guid.NewGuid(), 1);
        bool[] accepted;
        if (direct)
        {
            Console.WriteLine("Atualização condicional");
            var first = left.ServiceProvider.GetRequiredService<StockLedger>();
            var second = right.ServiceProvider.GetRequiredService<StockLedger>();
            accepted = await Task.WhenAll(
                first.Withdraw(part.Id, lia, CancellationToken.None),
                second.Withdraw(part.Id, mauro, CancellationToken.None));
            var tracked = await a.Parts.FindAsync(part.Id);
            Console.WriteLine($"Saldo rastreado={tracked!.Balance}");
        }
        else
        {
            Console.WriteLine("Versão original");
            Debits.Prepare(a, reads[0], lia);
            Debits.Prepare(b, reads[1], mauro);
            accepted = await Task.WhenAll(
                Debits.Save(a, CancellationToken.None),
                Debits.Save(b, CancellationToken.None));
        }

        var result = await seed.Parts.Where(p => p.Id == part.Id)
            .Select(p => new { p.Balance, Count = p.Withdrawals.Count,
                Total = p.Withdrawals.Sum(w => w.Quantity) }).SingleAsync();
        var ok = accepted.Count(v => v);
        var stored = await seed.Withdrawals.Where(w => w.PartId == part.Id)
            .Select(w => w.Operation).SingleAsync();
        var winner = accepted[0] ? lia : mauro;
        if (stored != winner.Operation)
            throw new Exception("O comprovante não pertence à operação aceita.");
        Console.WriteLine($"Aceitas={ok} saldo={result.Balance} retiradas={result.Count} total={result.Total}");
        if (ok != 1 || result.Balance != 0 || result.Count != 1 || result.Total != 1)
            throw new Exception("Apenas uma retirada deveria ter sido confirmada.");
    }

    private static Task<int> Session(Inventory db) => db.Database
        .SqlQuery<int>($"""SELECT pg_backend_pid() AS "Value" """).SingleAsync();
}
