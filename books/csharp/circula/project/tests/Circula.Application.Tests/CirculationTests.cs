using Circula.Application.Circulation;
using Circula.Domain.Circulation;
using Xunit;

namespace Circula.Application.Tests;

public sealed class CirculationTests
{
    private static readonly DateTimeOffset Now =
        new DateTimeOffset(2026, 12, 14, 12, 0, 0, TimeSpan.Zero).AddTicks(12_340);

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("leitor 42")]
    [InlineData("JOSÉ")]
    [InlineData("1234567890123456789012345678901")]
    public async Task InvalidCodeDoesNotReachTheStore(string? input)
    {
        var store = new RecordingStore();
        var useCases = new CirculationUseCases(store, new FixedClock());

        var result = await useCases.BorrowAsync(Guid.NewGuid(), input, CancellationToken.None);

        Assert.Equal(BorrowStatus.InvalidMemberCode, result.Status);
        Assert.Null(result.Receipt);
        Assert.Null(store.Received);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(30)]
    public async Task LengthIsCheckedAfterTrimming(int length)
    {
        var store = new RecordingStore();
        var useCases = new CirculationUseCases(store, new FixedClock());
        var code = new string('a', length);

        var result = await useCases.BorrowAsync(Guid.NewGuid(), $" {code} ", CancellationToken.None);

        Assert.Equal(BorrowStatus.Created, result.Status);
        Assert.Equal(code, store.Received?.MemberCode);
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

    [Fact]
    public async Task ReturnPassesLoanIdAndTimeToTheStore()
    {
        var store = new RecordingStore();
        var useCases = new CirculationUseCases(store, new FixedClock());
        var loanId = Guid.NewGuid();

        var status = await useCases.ReturnAsync(loanId, CancellationToken.None);

        Assert.Equal(ReturnStatus.Returned, status);
        Assert.Equal(loanId, store.ReturnedId);
        Assert.Equal(Now, store.ReturnedAt);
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

        public Guid? ReturnedId { get; private set; }
        public DateTimeOffset? ReturnedAt { get; private set; }

        public Task<ReturnStatus> ReturnAsync(Guid loanId, DateTimeOffset now, CancellationToken ct)
        {
            ReturnedId = loanId;
            ReturnedAt = now;
            return Task.FromResult(ReturnStatus.Returned);
        }
    }
}
