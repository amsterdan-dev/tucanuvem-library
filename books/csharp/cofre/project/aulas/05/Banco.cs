using Npgsql;

public sealed class Banco : IAsyncDisposable
{
    public readonly NpgsqlDataSource Fonte;
    readonly string esquema = "ensaio_" + Guid.NewGuid().ToString("N");

    public Banco()
    {
        var opcoes = new NpgsqlConnectionStringBuilder {
            Host = "db", GssEncryptionMode = GssEncryptionMode.Disable, Database = "postgres", Username = "postgres",
            Password = File.ReadAllText("/acesso/banco").Trim(), SearchPath = esquema
        };
        Fonte = NpgsqlDataSource.Create(opcoes.ConnectionString);
    }

    public async Task Abrir()
    {
        await using var cmd = Fonte.CreateCommand($"""
            CREATE SCHEMA {esquema};
            CREATE TABLE documentos(id uuid PRIMARY KEY, dona text NOT NULL, titulo text NOT NULL);
            CREATE TABLE trilha(id uuid PRIMARY KEY REFERENCES documentos, pessoa text NOT NULL, acao text NOT NULL);
            """);
        await cmd.ExecuteNonQueryAsync();
    }

    public static async Task Registrar(NpgsqlConnection c, Guid id, string dona, string titulo)
    {
        await using var cmd = new NpgsqlCommand(
            "INSERT INTO documentos(id,dona,titulo) VALUES ($1,$2,$3)", c);
        cmd.Parameters.AddWithValue(id);
        cmd.Parameters.AddWithValue(dona);
        cmd.Parameters.AddWithValue(titulo);
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task<string?> Titulo(Guid id, string dona)
    {
        await using var cmd = Fonte.CreateCommand(
            "SELECT titulo FROM documentos WHERE id=$1 AND dona=$2");
        cmd.Parameters.AddWithValue(id);
        cmd.Parameters.AddWithValue(dona);
        return await cmd.ExecuteScalarAsync() as string;
    }

    public async Task<(long, long)> Contar()
    {
        await using var cmd = Fonte.CreateCommand(
            "SELECT (SELECT count(*) FROM documentos), (SELECT count(*) FROM trilha)");
        await using var r = await cmd.ExecuteReaderAsync();
        await r.ReadAsync();
        return (r.GetInt64(0), r.GetInt64(1));
    }

    public async ValueTask DisposeAsync()
    {
        await using (var cmd = Fonte.CreateCommand($"DROP SCHEMA IF EXISTS {esquema} CASCADE"))
            await cmd.ExecuteNonQueryAsync();
        await Fonte.DisposeAsync();
    }
}
