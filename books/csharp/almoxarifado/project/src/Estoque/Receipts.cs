using Microsoft.EntityFrameworkCore;

record Receipt(Guid Operation, int PartId, int Quantity);

static class Receipts
{
    public static async Task<IResult> Submit(int id, Order order, Inventory db,
        StockLedger ledger, CancellationToken ct)
    {
        if (id <= 0 || order.Operation == Guid.Empty || order.Quantity <= 0)
            return Results.BadRequest();

        var intent = new Receipt(order.Operation, id, order.Quantity);
        var previous = await Find(db, order.Operation, ct);
        if (previous is not null) return Match(previous, intent);
        if (await ledger.Withdraw(id, order, ct)) return Results.Ok(intent);

        // Outra transação pode ter confirmado a operação depois da consulta inicial.
        var saved = await Find(db, order.Operation, ct);
        return saved is null ? Results.Conflict() : Match(saved, intent);
    }

    private static IResult Match(Receipt saved, Receipt intent) =>
        saved == intent ? Results.Ok(saved) : Results.Conflict();

    private static Task<Receipt?> Find(Inventory db, Guid key, CancellationToken ct) =>
        db.Withdrawals.Where(w => w.Operation == key)
            .Select(w => new Receipt(w.Operation, w.PartId, w.Quantity))
            .SingleOrDefaultAsync(ct);
}
