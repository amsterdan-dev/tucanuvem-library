using Circula.Application.Circulation;
using Circula.Domain.Circulation;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Circula.Infrastructure.Circulation;

public sealed class PostgresLoanStore(CirculaDb db) : ILoanStore
{
    public Task<LoanReceipt?> FindAsync(Guid id, CancellationToken ct) =>
        db.Loans.AsNoTracking().Where(loan => loan.Id == id)
            .Select(loan => new LoanReceipt(loan.Id, loan.BookId, loan.BorrowedAt, loan.ReturnedAt))
            .SingleOrDefaultAsync(ct);

    public async Task<BorrowResult> TryBorrowAsync(Loan loan, CancellationToken ct)
    {
        if (!await db.Books.AnyAsync(book => book.Id == loan.BookId, ct))
            return new BorrowResult(BorrowStatus.MissingBook);

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        db.Loans.Add(loan);
        try
        {
            await db.SaveChangesAsync(ct);

            // A inserção pode ter esperado outra transação devolver o exemplar.
            var outOfOrder = await db.Loans.AnyAsync(existing =>
                existing.BookId == loan.BookId && existing.ReturnedAt > loan.BorrowedAt, ct);
            if (outOfOrder)
            {
                await transaction.RollbackAsync(ct);
                db.Entry(loan).State = EntityState.Detached;
                return new BorrowResult(BorrowStatus.InvalidClock);
            }

            await transaction.CommitAsync(ct);
            return new BorrowResult(BorrowStatus.Created, LoanReceipt.From(loan));
        }
        catch (DbUpdateException error) when (error.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
            ConstraintName: CirculaDb.ActiveLoanIndex
        })
        {
            db.Entry(loan).State = EntityState.Detached;
            return new BorrowResult(BorrowStatus.AlreadyBorrowed);
        }
    }

    public async Task<ReturnStatus> ReturnAsync(Guid loanId, DateTimeOffset now, CancellationToken ct)
    {
        var changed = await db.Loans
            .Where(loan => loan.Id == loanId && loan.ReturnedAt == null && loan.BorrowedAt <= now)
            .ExecuteUpdateAsync(setters => setters.SetProperty(loan => loan.ReturnedAt, now), ct);

        if (changed == 1)
            return ReturnStatus.Returned;

        var loan = await FindAsync(loanId, ct);
        if (loan is null)
            return ReturnStatus.MissingLoan;

        return loan.ReturnedAt.HasValue ? ReturnStatus.Returned : ReturnStatus.InvalidClock;
    }
}
