using Microsoft.EntityFrameworkCore;
using Npgsql;

sealed class StockLedger(Inventory db)
{
    public async Task<bool> Withdraw(int id, Order order, CancellationToken ct)
    {
        if (order.Quantity <= 0 || order.Operation == Guid.Empty)
            throw new ArgumentException("Pedido inválido.", nameof(order));

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var affected = await db.Parts
            .Where(p => p.Id == id && p.Balance >= order.Quantity)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(p => p.Balance, p => p.Balance - order.Quantity), ct);
        if (affected == 0) return false;

        db.Withdrawals.Add(new Withdrawal
        {
            PartId = id, Operation = order.Operation, Quantity = order.Quantity
        });
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException e) when (e.InnerException is PostgresException
            { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: "ux_operation" })
        {
            return false;
        }

        await tx.CommitAsync(ct);
        return true;
    }

    public static async Task<IResult> Take(int id, Order order, StockLedger ledger, CancellationToken ct)
    {
        if (order.Quantity <= 0 || order.Operation == Guid.Empty) return Results.BadRequest();
        return await ledger.Withdraw(id, order, ct) ? Results.NoContent() : Results.Conflict();
    }
}
