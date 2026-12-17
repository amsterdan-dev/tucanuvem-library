using Circula.Application.Catalog;
using Circula.Domain.Catalog;
using Microsoft.EntityFrameworkCore;

namespace Circula.Infrastructure.Catalog;

public sealed class PostgresBookStore(CirculaDb db) : IBookStore
{
    public Task<Book[]> ListAsync(int offset, int limit, CancellationToken ct) =>
        db.Books.AsNoTracking().OrderBy(book => book.Id).Skip(offset).Take(limit).ToArrayAsync(ct);

    public Task<Book?> FindAsync(Guid id, CancellationToken ct) =>
        db.Books.AsNoTracking().SingleOrDefaultAsync(book => book.Id == id, ct);

    public async Task AddAsync(Book book, CancellationToken ct)
    {
        db.Books.Add(book);
        await db.SaveChangesAsync(ct);
    }
}
