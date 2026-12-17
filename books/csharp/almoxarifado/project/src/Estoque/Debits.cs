using Microsoft.EntityFrameworkCore;
using Npgsql;

record Order(Guid Operation, int Quantity);

static class Debits
{
    public static async Task<IResult> Take(int id, Order order, Inventory db, CancellationToken ct)
    {
        if (order.Operation == Guid.Empty || order.Quantity <= 0) return Results.BadRequest();
        var part = await db.Parts.SingleOrDefaultAsync(p => p.Id == id, ct);
        if (part is null) return Results.NotFound();
        if (part.Balance < order.Quantity) return Results.Conflict();
        Prepare(db, part, order);
        return await Save(db, ct) ? Results.NoContent() : Results.Conflict();
    }

    public static void Prepare(Inventory db, Part part, Order order)
    {
        part.Balance -= order.Quantity;
        db.Withdrawals.Add(new Withdrawal
        {
            PartId = part.Id, Operation = order.Operation, Quantity = order.Quantity
        });
    }

    public static async Task<bool> Save(Inventory db, CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
            return true;
        }
        catch (DbUpdateConcurrencyException)
        {
            return false;
        }
        catch (DbUpdateException e) when (e.InnerException is PostgresException
            { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: "ux_operation" })
        {
            return false;
        }
    }
}
