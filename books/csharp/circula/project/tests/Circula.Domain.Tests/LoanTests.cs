using Circula.Domain.Circulation;
using Xunit;

namespace Circula.Domain.Tests;

public sealed class LoanTests
{
    private static readonly DateTimeOffset Start =
        new(2026, 12, 14, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void NewLoanIsActive()
    {
        var loan = NewLoan();

        Assert.True(loan.IsActive);
        Assert.Null(loan.ReturnedAt);
    }

    [Fact]
    public void RepeatedReturnKeepsTheFirstTimestamp()
    {
        var loan = NewLoan();
        var first = Start.AddHours(1);

        loan.Return(first);
        loan.Return(first.AddHours(1));
        loan.Return(Start.AddSeconds(-1));

        Assert.False(loan.IsActive);
        Assert.Equal(first, loan.ReturnedAt);
    }

    [Fact]
    public void LoanStoresBothInstantsInUtc()
    {
        var pickup = new DateTimeOffset(2026, 12, 14, 9, 0, 0, TimeSpan.FromHours(-3));
        var dropoff = new DateTimeOffset(2026, 12, 14, 8, 30, 0, TimeSpan.FromHours(-4));
        var loan = new Loan(Guid.NewGuid(), Guid.NewGuid(), "LEITOR-42", pickup);

        loan.Return(dropoff);

        Assert.Equal(Start, loan.BorrowedAt);
        Assert.Equal(TimeSpan.Zero, loan.BorrowedAt.Offset);
        Assert.Equal(Start.AddMinutes(30), loan.ReturnedAt);
        Assert.Equal(TimeSpan.Zero, loan.ReturnedAt?.Offset);
    }

    [Fact]
    public void ReturnAtBorrowTimeIsAllowed()
    {
        var loan = NewLoan();

        loan.Return(Start);

        Assert.Equal(Start, loan.ReturnedAt);
    }

    [Fact]
    public void ReturnBeforeBorrowIsRejected()
    {
        var loan = NewLoan();

        Assert.Throws<ArgumentOutOfRangeException>(() => loan.Return(Start.AddSeconds(-1)));
        Assert.True(loan.IsActive);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void RejectsBlankMemberCode(string code)
    {
        Assert.ThrowsAny<ArgumentException>(() =>
            new Loan(Guid.NewGuid(), Guid.NewGuid(), code, Start));
    }

    private static Loan NewLoan() =>
        new(Guid.NewGuid(), Guid.NewGuid(), "LEITOR-42", Start);
}
