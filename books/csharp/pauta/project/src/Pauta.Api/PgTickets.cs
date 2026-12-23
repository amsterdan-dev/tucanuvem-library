using Npgsql;
using NpgsqlTypes;

sealed class PgTickets(NpgsqlDataSource source) : ITickets
{
    private static Ticket Row(NpgsqlDataReader row) =>
        new(row.GetInt32(0), row.GetString(1), row.GetString(2), row.GetBoolean(3));

    public async Task<Snapshot?> Find(int id, CancellationToken ct)
    {
        await using var cmd = source.CreateCommand("""
            SELECT id, title, priority, closed, version FROM tickets WHERE id = $1
            """);
        cmd.Parameters.AddWithValue(id);
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        return await reader.ReadAsync(ct) ? new Snapshot(Row(reader), reader.GetGuid(4)) : null;
    }

    public async Task<Page> List(int after, int limit, string? priority, CancellationToken ct)
    {
        await using var cmd = source.CreateCommand("""
            SELECT id, title, priority, closed FROM tickets
            WHERE id > $1 AND ($2::text IS NULL OR priority = $2)
            ORDER BY id LIMIT $3
            """);
        cmd.Parameters.AddWithValue(after);
        cmd.Parameters.AddWithValue(NpgsqlDbType.Text, (object?)priority ?? DBNull.Value);
        cmd.Parameters.AddWithValue(limit + 1);
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        var rows = new List<Ticket>();
        while (await reader.ReadAsync(ct)) rows.Add(Row(reader));
        return Page.From(rows.ToArray(), limit);
    }

    public async Task<Ticket?> Create(Edit edit, Guid? key, CancellationToken ct)
    {
        await using var insert = source.CreateCommand("""
            INSERT INTO tickets (title, priority, request_key, initial_title, initial_priority)
            VALUES ($1, $2, $3, $1, $2)
            ON CONFLICT (request_key) DO NOTHING RETURNING id
            """);
        insert.Parameters.AddWithValue(edit.Title!);
        insert.Parameters.AddWithValue(edit.Priority!);
        insert.Parameters.AddWithValue(NpgsqlDbType.Uuid, (object?)key ?? DBNull.Value);
        if (await insert.ExecuteScalarAsync(ct) is int id)
            return new Ticket(id, edit.Title!, edit.Priority!);

        await using var original = source.CreateCommand("""
            SELECT id, initial_title, initial_priority, false FROM tickets WHERE request_key = $1
            """);
        original.Parameters.AddWithValue(key!.Value);
        await using var reader = await original.ExecuteReaderAsync(ct);
        if (!await reader.ReadAsync(ct)) throw new InvalidOperationException("Recibo ausente.");
        var old = Row(reader);
        return old.Title == edit.Title && old.Priority == edit.Priority ? old : null;
    }

    public async Task<int> Close(int id, CancellationToken ct)
    {
        await using var cmd = source.CreateCommand("""
            UPDATE tickets SET closed = true, version = gen_random_uuid()
            WHERE id = $1 AND NOT closed
            """);
        cmd.Parameters.AddWithValue(id);
        if (await cmd.ExecuteNonQueryAsync(ct) == 1) return 204;
        return (await Find(id, ct))?.Value.Closed == true ? 204 : 404;
    }

    public async Task<int> Replace(int id, Edit edit, string[] expected, CancellationToken ct)
    {
        await using var cmd = source.CreateCommand("""
            UPDATE tickets SET title = $2, priority = $3, version = gen_random_uuid()
            WHERE id = $1 AND NOT closed
              AND ('"' || replace(version::text, '-', '') || '"') = ANY($4)
            """);
        cmd.Parameters.AddWithValue(id);
        cmd.Parameters.AddWithValue(edit.Title!);
        cmd.Parameters.AddWithValue(edit.Priority!);
        cmd.Parameters.AddWithValue(expected);
        if (await cmd.ExecuteNonQueryAsync(ct) == 1) return 204;

        var current = await Find(id, ct);
        return current is null ? 404 : current.Value.Closed ? 409 : 412;
    }
}
