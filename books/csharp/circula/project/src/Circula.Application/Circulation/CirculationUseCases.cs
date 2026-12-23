using Circula.Domain.Circulation;

namespace Circula.Application.Circulation;

public sealed record LoanReceipt(Guid Id, Guid BookId, DateTimeOffset BorrowedAt, DateTimeOffset? ReturnedAt)
{
    public static LoanReceipt From(Loan loan) =>
        new(loan.Id, loan.BookId, loan.BorrowedAt, loan.ReturnedAt);
}

public enum BorrowStatus { Created, MissingBook, AlreadyBorrowed, InvalidMemberCode, InvalidClock }
public sealed record BorrowResult(BorrowStatus Status, LoanReceipt? Receipt = null);
public enum ReturnStatus { Returned, MissingLoan, InvalidClock }

public interface ILoanStore
{
    Task<LoanReceipt?> FindAsync(Guid id, CancellationToken ct);
    Task<BorrowResult> TryBorrowAsync(Loan loan, CancellationToken ct);
    Task<ReturnStatus> ReturnAsync(Guid loanId, DateTimeOffset now, CancellationToken ct);
}

public sealed class CirculationUseCases(ILoanStore store, TimeProvider clock)
{
    public Task<LoanReceipt?> FindAsync(Guid id, CancellationToken ct) => store.FindAsync(id, ct);

    public Task<BorrowResult> BorrowAsync(Guid bookId, string? input, CancellationToken ct)
    {
        var code = input?.Trim();
        if (code is null || code.Length is < 1 or > 30 ||
            !code.All(character => char.IsAsciiLetterOrDigit(character) || character == '-'))
        {
            return Task.FromResult(new BorrowResult(BorrowStatus.InvalidMemberCode));
        }

        var loan = new Loan(Guid.NewGuid(), bookId, code, GetCurrentTime());
        return store.TryBorrowAsync(loan, ct);
    }

    public Task<ReturnStatus> ReturnAsync(Guid id, CancellationToken ct) =>
        store.ReturnAsync(id, GetCurrentTime(), ct);

    private DateTimeOffset GetCurrentTime()
    {
        var utc = clock.GetUtcNow();
        return utc.AddTicks(-(utc.Ticks % 10));
    }
}
