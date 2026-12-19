static partial class Esteira
{
    static async Task<int> Ultima(NpgsqlConnection db, int feira, string origem,
                                  CancellationToken token = default)
    {
        await using var cmd = new NpgsqlCommand(
            "SELECT origem, ultima FROM recibo WHERE feira=$1", db);
        cmd.Parameters.AddWithValue(feira);
        await using var leitor = await cmd.ExecuteReaderAsync(token);
        if (!await leitor.ReadAsync(token)) return 0;
        if (leitor.GetString(0) != origem) throw new InvalidDataException("outra remessa");
        return leitor.GetInt32(1);
    }

    static async Task Gravar(NpgsqlConnection db, int feira, string origem, Oferta[] lote,
                             CancellationToken token, bool cair = false, bool separar = false)
    {
        var estados = await Conferir(lote, token);
        await using var tx = await db.BeginTransactionAsync(token);
        await Copiar(db, feira, lote, estados, token);
        if (separar) await tx.CommitAsync(token);
        if (cair) throw new IOException("parada antes do recibo");
        const string sql = """
            INSERT INTO recibo(feira,origem,ultima) VALUES ($1,$2,$3)
            ON CONFLICT (feira) DO UPDATE SET ultima=excluded.ultima
            WHERE recibo.origem=$2 AND recibo.ultima=$4
            """;
        await using var cmd = new NpgsqlCommand(sql, db);
        cmd.Parameters.AddWithValue(feira);
        cmd.Parameters.AddWithValue(origem);
        cmd.Parameters.AddWithValue(lote[^1].Numero);
        cmd.Parameters.AddWithValue(lote[0].Numero - 1);
        if (await cmd.ExecuteNonQueryAsync(token) != 1) throw new InvalidDataException("ordem");
        await tx.CommitAsync(token);
    }

    public static async Task Aula15(bool erro, string[] args)
    {
        await using var db = await Abrir();
        await Preparar(db);
        await Gravar(db, 15, "A", [new(1, 790, 6)], default);
        try { await Gravar(db, 15, "A", [new(2, -1, 3)], default, true, erro); }
        catch (IOException e) when (e.Message == "parada antes do recibo") {}
        await using var outro = await Abrir();
        int ultima = await Ultima(outro, 15, "A");
        long total = await Contar(outro, 15);
        Console.WriteLine($"marco={ultima} gravadas={total}");
        Exigir(ultima == 1 && total == 1, "marco separado");
        if (ultima < 2) await Gravar(outro, 15, "A", [new(2, -1, 3)], default);
        if (await Ultima(db, 15, "A") != 2 || await Contar(db, 15) != 2)
            throw new Exception("retomada");
        try { await Ultima(db, 15, "B"); throw new Exception("origem não verificada"); }
        catch (InvalidDataException e) when (e.Message == "outra remessa") {}
    }
}
