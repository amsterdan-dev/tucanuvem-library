using Npgsql;

static class Cobertura
{
    public static async Task<int> Comparar(NpgsqlDataSource fonte, bool juntas)
    {
        const string turno = "portao";
        await using var a = await fonte.OpenConnectionAsync();
        await using var b = await fonte.OpenConnectionAsync();
        await Dados.Preparar(a, turno);

        await using var ta = await a.BeginTransactionAsync();
        await using var tb = await b.BeginTransactionAsync();
        int viuA = await Dados.Contar(a, turno);
        int viuB = juntas ? await Dados.Contar(b, turno) : -1;

        if (viuA > 1) await Saida.Registrar(a, turno, "Lia");
        await ta.CommitAsync();

        if (!juntas) viuB = await Dados.Contar(b, turno);
        if (viuB > 1) await Saida.Registrar(b, turno, "Rui");
        await tb.CommitAsync();

        Console.WriteLine($"Lia viu={viuA} Rui viu={viuB}");
        return await Auditar(fonte, turno);
    }

    public static async Task<int> Auditar(NpgsqlDataSource fonte, string turno)
    {
        await using var c = await fonte.OpenConnectionAsync();
        await using var cmd = new NpgsqlCommand("""
            SELECT count(*) FILTER (WHERE p.ativa), count(r.pessoa),
                   count(*) FILTER (WHERE p.ativa = (r.pessoa IS NOT NULL))
            FROM presenca p LEFT JOIN recibo r USING (turno, pessoa)
            WHERE p.turno = $1
            """, c);
        cmd.Parameters.AddWithValue(turno);
        await using var leitura = await cmd.ExecuteReaderAsync();
        await leitura.ReadAsync();
        long ativas = leitura.GetInt64(0);
        long recibos = leitura.GetInt64(1);
        long divergencias = leitura.GetInt64(2);
        Console.WriteLine($"cobertura={ativas} recibos={recibos}");
        if (divergencias != 0)
        {
            Console.WriteLine($"pares incorretos={divergencias}");
            return 19;
        }
        return (ativas, recibos) switch { (0, 2) => 18, (1, 1) => 0, _ => 19 };
    }
}
