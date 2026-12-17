using Npgsql;

public sealed class Banco(NpgsqlDataSource fonte)
{
    public static NpgsqlDataSource Abrir(string nome)
    {
        string? chave = Environment.GetEnvironmentVariable("BANCO_CHAVE");
        if (string.IsNullOrWhiteSpace(chave)) throw new InvalidOperationException("Falta BANCO_CHAVE");
        return NpgsqlDataSource.Create(new NpgsqlConnectionStringBuilder
        {
            Host = "db", Database = nome, Username = "caixa", Password = chave
        }.ToString());
    }

    public async Task<List<Fato>> Listar(Guid id, CancellationToken ct,
        int depois = 0, NpgsqlConnection? conexao = null, int ate = int.MaxValue)
    {
        const string sql = """
            SELECT versao, operacao, tipo, formato, dados::text
            FROM eventos WHERE sessao = $1
            AND versao > $2 AND versao <= $3 ORDER BY versao
            """;
        await using var cmd = conexao is null ? fonte.CreateCommand(sql) : new NpgsqlCommand(sql, conexao);
        cmd.Parameters.AddWithValue(id);
        cmd.Parameters.AddWithValue(depois);
        cmd.Parameters.AddWithValue(ate);
        await using var r = await cmd.ExecuteReaderAsync(ct);
        var fatos = new List<Fato>();
        while (await r.ReadAsync(ct))
        {
            var linha = new Linha(r.GetInt32(0), r.GetGuid(1), r.GetString(2),
                r.GetInt32(3), r.GetString(4));
            fatos.Add(linha.Ler());
        }
        return fatos;
    }

    public async Task<bool> Adicionar(Guid id, Fato f, CancellationToken ct)
    {
        var linha = Linha.Gravar(f);
        await using var cmd = fonte.CreateCommand("""
            INSERT INTO eventos(sessao, versao, operacao, tipo, formato, dados)
            VALUES ($1, $2, $3, $4, $5, $6::jsonb)
            ON CONFLICT DO NOTHING
            """);
        cmd.Parameters.AddWithValue(id);
        cmd.Parameters.AddWithValue(linha.Versao);
        cmd.Parameters.AddWithValue(linha.Operacao);
        cmd.Parameters.AddWithValue(linha.Tipo);
        cmd.Parameters.AddWithValue(linha.Formato);
        cmd.Parameters.AddWithValue(linha.Dados);
        return await cmd.ExecuteNonQueryAsync(ct) == 1;
    }
}
