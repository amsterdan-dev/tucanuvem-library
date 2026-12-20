using Npgsql;

public sealed class Projetor(NpgsqlDataSource fonte, Banco banco)
{
    public async Task<Mapa> Ler(Guid id, CancellationToken ct)
    {
        await using var cmd = fonte.CreateCommand("SELECT versao, livres FROM mapas WHERE sessao = $1");
        cmd.Parameters.AddWithValue(id);
        await using var r = await cmd.ExecuteReaderAsync(ct);
        if (!await r.ReadAsync(ct)) return Consulta.Montar([]);
        return new(r.GetInt32(0), r.GetFieldValue<int[]>(1));
    }

    public async Task<Mapa> Avancar(Guid id, CancellationToken ct, bool refazer = false)
    {
        await using var c = await fonte.OpenConnectionAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var atual = await Bloquear(c, id, ct, refazer);
        var fila = await banco.Listar(id, ct, atual.Versao, c);
        if (DepoisDeLer is { } observar) await observar();
        if (refazer) Escrita.Repor(fila);
        else if (fila.Any(f => f.Cancelada is not null))
        {
            var historia = atual.Versao == 0
                ? fila
                : await banco.Listar(id, ct, 0, c, fila[^1].Versao);
            Escrita.Repor(historia);
        }
        var mapa = Consulta.Continuar(atual, fila);
        if (refazer || fila.Count > 0) await Salvar(c, id, mapa, ct);
        await tx.CommitAsync(ct);
        return mapa;
    }

    public Func<Task>? DepoisDeLer { get; init; }

    private static async Task<Mapa> Bloquear(NpgsqlConnection c, Guid id, CancellationToken ct, bool refazer)
    {
        await using var inicio = new NpgsqlCommand("""
            INSERT INTO mapas VALUES ($1, 0, ARRAY[1,2,3,4]) ON CONFLICT DO NOTHING
            """, c);
        inicio.Parameters.AddWithValue(id);
        await inicio.ExecuteNonQueryAsync(ct);
        await using var cmd = new NpgsqlCommand("""
            SELECT versao, livres FROM mapas WHERE sessao = $1 FOR UPDATE
            """, c);
        cmd.Parameters.AddWithValue(id);
        await using var r = await cmd.ExecuteReaderAsync(ct);
        if (!await r.ReadAsync(ct)) throw new InvalidDataException("Mapa ausente");
        if (refazer) return Consulta.Montar([]);
        return new(r.GetInt32(0), r.GetFieldValue<int[]>(1));
    }

    private static async Task Salvar(NpgsqlConnection c, Guid id, Mapa mapa, CancellationToken ct)
    {
        await using var cmd = new NpgsqlCommand("""
            UPDATE mapas SET versao = $2, livres = $3 WHERE sessao = $1
            """, c);
        cmd.Parameters.AddWithValue(id);
        cmd.Parameters.AddWithValue(mapa.Versao);
        cmd.Parameters.AddWithValue(mapa.Livres);
        if (await cmd.ExecuteNonQueryAsync(ct) != 1) throw new InvalidDataException("Mapa ausente");
    }
}
