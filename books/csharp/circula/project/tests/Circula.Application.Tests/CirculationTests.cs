using Circula.Application.Circulation;
using Circula.Domain.Circulation;
using Xunit;

namespace Circula.Application.Tests;

public sealed class CirculationTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 14, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task InvalidCodeDoesNotReachTheStore()
    {
        var store = new RecordingStore();
        var useCases = new CirculationUseCases(store, new FixedClock());

        var result = await useCases.BorrowAsync(Guid.NewGuid(), "leitor 42", CancellationToken.None);

        Assert.Equal(BorrowStatus.InvalidMemberCode, result.Status);
        Assert.Null(store.Received);
    }

    [Fact]
    public async Task BorrowPassesNormalizedCodeAndTimeToTheStore()
    {
        var store = new RecordingStore();
        var useCases = new CirculationUseCases(store, new FixedClock());
        var bookId = Guid.NewGuid();

        var result = await useCases.BorrowAsync(bookId, " LEITOR-87 ", CancellationToken.None);

        var received = Assert.IsType<Loan>(store.Received);
        Assert.Equal("LEITOR-87", received.MemberCode);
        Assert.Equal(bookId, received.BookId);
        Assert.Equal(BorrowStatus.Created, result.Status);
        Assert.Equal(Now, received.BorrowedAt);
        Assert.Equal(Now, result.Receipt?.BorrowedAt);

        await useCases.BorrowAsync(Guid.NewGuid(), "LEITOR-42", CancellationToken.None);
        Assert.Equal("LEITOR-42", store.Received?.MemberCode);
    }

    private sealed class FixedClock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => Now.AddTicks(7);
    }

    private sealed class RecordingStore : ILoanStore
    {
        public Loan? Received { get; private set; }

        public Task<BorrowResult> TryBorrowAsync(Loan loan, CancellationToken ct)
        {
            Received = loan;
            return Task.FromResult(new BorrowResult(BorrowStatus.Created, LoanReceipt.From(loan)));
        }

        public Task<LoanReceipt?> FindAsync(Guid id, CancellationToken ct) =>
            throw new NotSupportedException();

        public Task<ReturnStatus> ReturnAsync(Guid id, DateTimeOffset now, CancellationToken ct) =>
            throw new NotSupportedException();
    }
}
