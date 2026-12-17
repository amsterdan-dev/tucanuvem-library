using Microsoft.Data.Sqlite;

namespace Infra;

public sealed class Banco
{
    private readonly string conexao;

    public Banco(string? arquivo)
    {
        conexao = new SqliteConnectionStringBuilder
        {
            DataSource = arquivo ?? Path.Combine(Path.GetTempPath(), "reembolsos.db"),
            Pooling = false,
            ForeignKeys = true
        }.ToString();
    }

    public SqliteConnection Abrir()
    {
        var db = new SqliteConnection(conexao);
        db.Open();
        return db;
    }

    public Banco Preparar()
    {
        using var db = Abrir();
        using var cmd = db.CreateCommand();
        cmd.CommandText = """
            CREATE TABLE IF NOT EXISTS despesas (
                codigo INTEGER PRIMARY KEY, titular TEXT NOT NULL,
                centavos INTEGER NOT NULL CHECK(centavos > 0)
            );
            CREATE TABLE IF NOT EXISTS pagamentos (
                codigo INTEGER PRIMARY KEY REFERENCES despesas(codigo),
                centavos INTEGER NOT NULL CHECK(centavos > 0)
            );
            CREATE TABLE IF NOT EXISTS auditoria (
                codigo INTEGER PRIMARY KEY REFERENCES pagamentos(codigo),
                operador TEXT NOT NULL, canal TEXT NOT NULL,
                instante TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP
            );
            INSERT INTO despesas VALUES (41,'lia',4280),(42,'rui',15500),(43,'lia',870)
            ON CONFLICT(codigo) DO NOTHING;
            """;
        cmd.ExecuteNonQuery();
        return this;
    }
}
