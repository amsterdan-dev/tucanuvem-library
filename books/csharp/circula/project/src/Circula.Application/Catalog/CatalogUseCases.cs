using Circula.Domain.Catalog;

namespace Circula.Application.Catalog;

public interface IBookStore
{
    Task<Book[]> ListAsync(int offset, int limit, CancellationToken ct);
    Task<Book?> FindAsync(Guid id, CancellationToken ct);
    Task AddAsync(Book book, CancellationToken ct);
}

public sealed class CatalogUseCases(IBookStore store)
{
    public Task<Book[]> ListAsync(int offset, int limit, CancellationToken ct) =>
        store.ListAsync(offset, limit, ct);

    public Task<Book?> FindAsync(Guid id, CancellationToken ct) =>
        store.FindAsync(id, ct);

    public async Task<Book?> RegisterAsync(string? input, CancellationToken ct)
    {
        var title = input?.Trim();
        if (title is null || title.Length is < 1 or > 200 || title.Contains('\0'))
            return null;

        var book = new Book(Guid.NewGuid(), title);
        await store.AddAsync(book, ct);
        return book;
    }
}
