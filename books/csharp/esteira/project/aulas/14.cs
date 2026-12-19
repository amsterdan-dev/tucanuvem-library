static partial class Esteira
{
    static async Task<NpgsqlConnection> Abrir()
    {
        var db = new NpgsqlConnection(Environment.GetEnvironmentVariable("PG"));
        await db.OpenAsync();
        return db;
    }

    static async Task Preparar(NpgsqlConnection db)
    {
        const string sql = """
            CREATE TABLE IF NOT EXISTS ofertas (
                feira int NOT NULL, numero int NOT NULL, centavos int NOT NULL,
                saldo int NOT NULL, aceita boolean NOT NULL, PRIMARY KEY (feira, numero));
            CREATE TABLE IF NOT EXISTS recibo (
                feira int PRIMARY KEY, origem text NOT NULL, ultima int NOT NULL);
            TRUNCATE ofertas, recibo
            """;
        await using var cmd = new NpgsqlCommand(sql, db);
        await cmd.ExecuteNonQueryAsync();
    }

    static async Task<long> Contar(NpgsqlConnection db, int feira)
    {
        await using var cmd = new NpgsqlCommand("SELECT count(*) FROM ofertas WHERE feira=$1", db);
        cmd.Parameters.AddWithValue(feira);
        return (long)(await cmd.ExecuteScalarAsync())!;
    }

    static async Task Copiar(NpgsqlConnection db, int feira, Oferta[] lote, bool[] aceita,
                             CancellationToken token)
    {
        await using var carga = await db.BeginBinaryImportAsync(
            "COPY ofertas(feira,numero,centavos,saldo,aceita) FROM STDIN (FORMAT BINARY)", token);
        for (int i = 0; i < lote.Length; i++)
        {
            token.ThrowIfCancellationRequested();
            carga.StartRow();
            carga.Write(feira, NpgsqlDbType.Integer);
            carga.Write(lote[i].Numero, NpgsqlDbType.Integer);
            carga.Write(lote[i].Centavos, NpgsqlDbType.Integer);
            carga.Write(lote[i].Saldo, NpgsqlDbType.Integer);
            carga.Write(aceita[i], NpgsqlDbType.Boolean);
        }
        if (await carga.CompleteAsync(token) != (ulong)lote.Length)
            throw new InvalidDataException("quantidade");
    }

    public static async Task Aula14(bool erro, string[] args)
    {
        await using var db = await Abrir();
        await Preparar(db);
        Oferta[] lote = [new(1, 790, 6), new(2, -1, 3)];
        try
        {
            await using var tx = await db.BeginTransactionAsync();
            await Copiar(db, 14, lote, await Conferir(lote, default), default);
            if (erro) await tx.CommitAsync();
            if (lote.Length != 3) throw new InvalidDataException("faltou a terceira");
            await tx.CommitAsync();
        }
        catch (InvalidDataException e) when (e.Message == "faltou a terceira") {}
        await using var observador = await Abrir();
        long visiveis = await Contar(observador, 14);
        Console.WriteLine($"visíveis={visiveis}");
        Exigir(visiveis == 0, "lote publicado cedo");
    }
}
