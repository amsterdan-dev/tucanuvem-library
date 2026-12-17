namespace Circula.Domain.Circulation;

public sealed class Loan
{
    private Loan() { }

    public Loan(Guid id, Guid bookId, string memberCode, DateTimeOffset borrowedAt)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(memberCode);
        Id = id;
        BookId = bookId;
        MemberCode = memberCode.Trim();
        BorrowedAt = borrowedAt.ToUniversalTime();
    }

    public Guid Id { get; private set; }
    public Guid BookId { get; private set; }
    public string MemberCode { get; private set; } = null!;
    public DateTimeOffset BorrowedAt { get; private set; }
    public DateTimeOffset? ReturnedAt { get; private set; }
    public bool IsActive => ReturnedAt is null;

    public void Return(DateTimeOffset now)
    {
        if (ReturnedAt.HasValue)
        {
            return;
        }

        ArgumentOutOfRangeException.ThrowIfLessThan(now, BorrowedAt);
        ReturnedAt = now.ToUniversalTime();
    }
}
