interface ITickets
{
    Task<Page> List(int after, int limit, string? priority, CancellationToken ct);
    Task<Snapshot?> Find(int id, CancellationToken ct);
    Task<Ticket?> Create(Edit edit, Guid? key, CancellationToken ct);
    Task<int> Close(int id, CancellationToken ct);
    Task<int> Replace(int id, Edit edit, string[] expected, CancellationToken ct);
}

sealed class MemoryTickets(TicketStore store) : ITickets
{
    public Task<Page> List(int after, int limit, string? priority, CancellationToken ct) =>
        Task.FromResult(store.List(after, limit, priority));

    public Task<Snapshot?> Find(int id, CancellationToken ct) =>
        Task.FromResult(store.Find(id));

    public Task<Ticket?> Create(Edit edit, Guid? key, CancellationToken ct) =>
        Task.FromResult(store.Create(edit, key));

    public Task<int> Close(int id, CancellationToken ct) =>
        Task.FromResult(store.Close(id));

    public Task<int> Replace(int id, Edit edit, string[] expected, CancellationToken ct) =>
        Task.FromResult(store.Replace(id, edit, expected));
}
