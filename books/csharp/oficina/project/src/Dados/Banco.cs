using Microsoft.Data.Sqlite;

namespace Dados;

public sealed class Banco(string caminho)
{
    public SqliteConnection Abrir()
    {
        var opcoes = new SqliteConnectionStringBuilder
        {
            DataSource = caminho, Pooling = false, ForeignKeys = true
        };
        var conexao = new SqliteConnection(opcoes.ToString());
        conexao.Open();
        return conexao;
    }

    public void Preparar()
    {
        using var conexao = Abrir();
        using var cmd = conexao.CreateCommand();
        cmd.CommandText = """
            CREATE TABLE IF NOT EXISTS casos (
                id TEXT PRIMARY KEY, versao INTEGER NOT NULL CHECK(versao > 0),
                servico TEXT NOT NULL, centavos INTEGER NOT NULL,
                aceita INTEGER NOT NULL, coberta INTEGER NOT NULL,
                controle INTEGER NOT NULL
            );
            CREATE TABLE IF NOT EXISTS liberacoes (
                ordem TEXT PRIMARY KEY REFERENCES casos(id),
                versao INTEGER NOT NULL CHECK(versao > 0)
            );
            CREATE TABLE IF NOT EXISTS painel (
                ordem TEXT PRIMARY KEY, versao INTEGER NOT NULL
            );
            """;
        cmd.ExecuteNonQuery();
    }
}
