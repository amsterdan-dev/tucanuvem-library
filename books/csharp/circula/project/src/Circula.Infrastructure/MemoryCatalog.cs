using Circula.Application.Catalog;
using Circula.Application.Circulation;
using Circula.Domain.Catalog;
using Circula.Domain.Circulation;

namespace Circula.Infrastructure;

public sealed class MemoryCatalog : IBookStore, ILoanStore
{
    private readonly Lock gate = new();
    private readonly Dictionary<Guid, Book> books = [];
    private readonly Dictionary<Guid, Loan> loans = [];

    public Task<Book[]> ListAsync(int offset, int limit, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        lock (gate)
        {
            return Task.FromResult(books.Values.OrderBy(book => book.Id)
                .Skip(offset).Take(limit).ToArray());
        }
    }

    public Task<Book?> FindAsync(Guid id, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        lock (gate)
        {
            return Task.FromResult(books.GetValueOrDefault(id));
        }
    }

    public Task AddAsync(Book book, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        lock (gate)
        {
            books.Add(book.Id, book);
            return Task.CompletedTask;
        }
    }

    Task<LoanReceipt?> ILoanStore.FindAsync(Guid id, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        lock (gate)
        {
            var loan = loans.GetValueOrDefault(id);
            return Task.FromResult(loan is null ? null : LoanReceipt.From(loan));
        }
    }

    public Task<BorrowResult> TryBorrowAsync(Loan loan, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        lock (gate)
        {
            if (!books.ContainsKey(loan.BookId))
                return Task.FromResult(new BorrowResult(BorrowStatus.MissingBook));

            if (loans.Values.Any(existing => existing.BookId == loan.BookId && existing.IsActive))
                return Task.FromResult(new BorrowResult(BorrowStatus.AlreadyBorrowed));

            if (loans.Values.Any(existing => existing.BookId == loan.BookId &&
                existing.ReturnedAt > loan.BorrowedAt))
                return Task.FromResult(new BorrowResult(BorrowStatus.InvalidClock));

            loans.Add(loan.Id, loan);
            return Task.FromResult(new BorrowResult(BorrowStatus.Created, LoanReceipt.From(loan)));
        }
    }

    public Task<ReturnStatus> ReturnAsync(Guid loanId, DateTimeOffset now, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        lock (gate)
        {
            if (!loans.TryGetValue(loanId, out var loan))
                return Task.FromResult(ReturnStatus.MissingLoan);

            if (loan.IsActive && now < loan.BorrowedAt)
                return Task.FromResult(ReturnStatus.InvalidClock);

            loan.Return(now);
            return Task.FromResult(ReturnStatus.Returned);
        }
    }
}
