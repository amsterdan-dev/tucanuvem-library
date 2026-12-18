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
        int ativas = await Dados.Contar(c, turno);
        int recibos = await Dados.Contar(c, turno, true);
        Console.WriteLine($"cobertura={ativas} recibos={recibos}");
        return (ativas, recibos) switch { (0, 2) => 18, (1, 1) => 0, _ => 19 };
    }
}
