sealed class TicketStore
{
    private readonly object gate = new();
    private readonly Dictionary<Guid, Ticket> receipts = new();
    private int lastId = 42;
    private readonly Dictionary<int, Snapshot> tickets = new()
    {
        [42] = new(new Ticket(42, "Erro ao imprmir", "normal"), Guid.NewGuid())
    };

    public Page List(int after, int limit, string? priority)
    {
        lock (gate)
        {
            var rows = tickets.Values.Select(s => s.Value)
                .Where(t => t.Id > after && (priority == null || t.Priority == priority))
                .OrderBy(t => t.Id).Take(limit + 1).ToArray();
            return Page.From(rows, limit);
        }
    }

    public Snapshot? Find(int id)
    {
        lock (gate)
            return tickets.GetValueOrDefault(id);
    }

    public Ticket? Create(Edit edit, Guid? key)
    {
        lock (gate)
        {
            if (key is Guid k && receipts.TryGetValue(k, out var old))
                return old.Title == edit.Title && old.Priority == edit.Priority ? old : null;

            var item = new Ticket(++lastId, edit.Title!, edit.Priority!);
            tickets.Add(item.Id, new(item, Guid.NewGuid()));
            if (key is Guid token) receipts.Add(token, item);
            return item;
        }
    }

    public int Close(int id)
    {
        lock (gate)
        {
            if (!tickets.TryGetValue(id, out var current)) return 404;
            if (!current.Value.Closed)
                tickets[id] = new(current.Value with { Closed = true }, Guid.NewGuid());
            return 204;
        }
    }

    public int Replace(int id, Edit edit, string[] expected)
    {
        lock (gate)
        {
            if (!tickets.TryGetValue(id, out var current)) return 404;
            if (current.Value.Closed) return 409;
            if (!expected.Contains(current.Tag, StringComparer.Ordinal)) return 412;
            tickets[id] = new(new Ticket(id, edit.Title!, edit.Priority!), Guid.NewGuid());
            return 204;
        }
    }
}
