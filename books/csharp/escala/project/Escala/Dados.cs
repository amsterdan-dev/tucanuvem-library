using Npgsql;

static class Dados
{
    public static async Task<int> Gravar(NpgsqlConnection c, string sql,
        params string[] valores)
    {
        await using var cmd = new NpgsqlCommand(sql, c);
        foreach (var valor in valores) cmd.Parameters.AddWithValue(valor);
        return await cmd.ExecuteNonQueryAsync();
    }

    public static async Task<int> Contar(NpgsqlConnection c, string turno, bool recibos = false)
    {
        string sql = recibos
            ? "SELECT count(*) FROM recibo WHERE turno = $1"
            : "SELECT count(*) FROM presenca WHERE turno = $1 AND ativa";
        await using var cmd = new NpgsqlCommand(sql, c);
        cmd.Parameters.AddWithValue(turno);
        return Convert.ToInt32(await cmd.ExecuteScalarAsync());
    }

    public static async Task Preparar(NpgsqlConnection c, string turno)
    {
        await using var tx = await c.BeginTransactionAsync();
        await Gravar(c, "DELETE FROM recibo WHERE turno = $1", turno);
        await Gravar(c, "DELETE FROM presenca WHERE turno = $1", turno);
        await Gravar(c, """
            INSERT INTO presenca (turno, pessoa)
            VALUES ($1, 'Lia'), ($1, 'Rui')
            """, turno);
        await tx.CommitAsync();
    }

    public static async Task<int> Inscrever(NpgsqlDataSource fonte, bool repetir)
    {
        await using var c = await fonte.OpenConnectionAsync();
        await Gravar(c, await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "tabelas.sql")));
        await Preparar(c, "manha");
        await Preparar(c, "tarde");
        bool duplicada = false;
        try
        {
            await Gravar(c, "INSERT INTO presenca (turno, pessoa) VALUES ($1, $2)",
                "manha", repetir ? "Lia" : "Bia");
        }
        catch (PostgresException erro) when (erro.SqlState == "23505")
        {
            duplicada = erro.TableName == "presenca" && erro.ConstraintName == "presenca_pkey";
            if (!duplicada) return 13;
            Console.WriteLine($"duplicada={erro.SqlState} regra={erro.ConstraintName}");
        }
        int manha = await Contar(c, "manha"), tarde = await Contar(c, "tarde");
        Console.WriteLine($"manhã={manha} tarde={tarde}");
        return (repetir, duplicada, manha, tarde) switch
        {
            (false, false, 3, 2) => 0,
            (true, true, 2, 2) => 12,
            _ => 13
        };
    }
}
