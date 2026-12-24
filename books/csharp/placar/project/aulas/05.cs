static partial class Placar
{
    record Lance(long Versao, string Equipe, int Total);

    static async Task Preparar()
    {
        await using var db = await Abrir();
        await Alterar(db, """
            CREATE TABLE IF NOT EXISTS diario(
                versao bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
                recibo text UNIQUE NOT NULL, equipe text NOT NULL, delta int NOT NULL,
                total int NOT NULL CHECK(total >= 0));
            TRUNCATE diario RESTART IDENTITY;
            """);
        foreach (var l in Esperado) await LanceNovo("inicio-" + l.Equipe, l.Equipe, l.Pontos);
    }

    static async Task<long> LanceNovo(string recibo, string equipe, int delta)
    {
        await using var db = await Abrir();
        await using var tx = await db.BeginTransactionAsync();
        await Valor(db, "SELECT pg_advisory_xact_lock(19)");
        if (await Valor(db, "SELECT versao FROM diario WHERE recibo=$1 AND equipe=$2 AND delta=$3",
            recibo, equipe, delta) is long antiga) return antiga;
        var v = (long)(await Valor(db, """
            INSERT INTO diario(recibo,equipe,delta,total)
              SELECT $1,$2,$3,coalesce(sum(delta),0)::int+$3 FROM diario WHERE equipe=$2
              RETURNING versao
            """, recibo, equipe, delta))!;
        await tx.CommitAsync();
        return v;
    }

    static async Task<Lance[]> Diario(long apos = 0)
    {
        await using var db = await Abrir();
        return await LerDiario(db, apos);
    }

    static async Task<Lance[]> LerDiario(NpgsqlConnection db, long apos)
    {
        await using var cmd = Comando(db,
            "SELECT versao,equipe,total FROM diario WHERE versao>$1 ORDER BY versao", apos);
        await using var r = await cmd.ExecuteReaderAsync();
        List<Lance> saida = [];
        while (await r.ReadAsync()) saida.Add(new(r.GetInt64(0), r.GetString(1), r.GetInt32(2)));
        return saida.ToArray();
    }

    public static async Task Aula05(bool erro, string[] args)
    {
        await Preparar();
        var v = await Task.WhenAll(LanceNovo("f4", "lago", 6), LanceNovo(erro ? "f5" : "f4", "lago", 6));
        var diario = await Diario();
        Console.WriteLine($"lançamentos={diario.Length} lago={diario[^1].Total}");
        Exigir(v[0] == v[1] && diario.Length == 4 && diario[^1].Total == 18, "súmula em dobro");
        async Task Recusar(string recibo, string equipe, int delta, string codigo)
        {
            try { await LanceNovo(recibo, equipe, delta); throw new Exception("alteração aceita"); }
            catch (PostgresException e) when (e.SqlState == codigo) { }
            if (!(await Diario()).SequenceEqual(diario)) throw new Exception("alterou o diário");
        }
        await Recusar("f4", "duna", 6, "23505");
        await Recusar("f4", "lago", 7, "23505");
        await Recusar("negativo", "lago", -19, "23514");
    }
}
