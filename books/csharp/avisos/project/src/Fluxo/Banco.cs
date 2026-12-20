using System.Text.Json;
using Microsoft.Data.Sqlite;

namespace Fluxo;

public sealed record Evento(int Versao, Aviso Aviso);
public sealed record Pendente(Guid Id, string Corpo);

public sealed partial class Banco(string arquivo)
{
    public SqliteConnection Abrir()
    {
        var opcoes = new SqliteConnectionStringBuilder
        {
            DataSource = arquivo, Pooling = false, ForeignKeys = true
        };
        var db = new SqliteConnection(opcoes.ToString());
        db.Open();
        return db;
    }

    public Banco Preparar()
    {
        using var db = Abrir();
        using var cmd = db.CreateCommand();
        cmd.CommandText = """
            CREATE TABLE IF NOT EXISTS pedidos(
                id TEXT PRIMARY KEY, texto TEXT NOT NULL, seguro INTEGER NOT NULL
            );
            CREATE TABLE IF NOT EXISTS saida(
                id TEXT PRIMARY KEY REFERENCES pedidos(id),
                corpo TEXT NOT NULL, publicado INTEGER NOT NULL DEFAULT 0
            );
            CREATE TABLE IF NOT EXISTS entrada(
                id TEXT PRIMARY KEY, texto TEXT NOT NULL, seguro INTEGER NOT NULL,
                estado TEXT NOT NULL
            );
            """;
        cmd.ExecuteNonQuery();
        return this;
    }

    public bool Registrar(Aviso aviso)
    {
        if (aviso.Id == Guid.Empty || string.IsNullOrWhiteSpace(aviso.Texto))
            throw new ArgumentException("Aviso inválido.");
        using var db = Abrir();
        using var tx = db.BeginTransaction();
        using var cmd = db.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = """
            INSERT INTO pedidos VALUES ($id,$texto,$seguro)
            ON CONFLICT(id) DO NOTHING
            """;
        cmd.Parameters.AddWithValue("$id", aviso.Id.ToString());
        cmd.Parameters.AddWithValue("$texto", aviso.Texto);
        cmd.Parameters.AddWithValue("$seguro", aviso.ComChave);
        if (cmd.ExecuteNonQuery() == 0)
        {
            cmd.CommandText = "SELECT 1 FROM pedidos WHERE id=$id AND texto=$texto AND seguro=$seguro";
            if (cmd.ExecuteScalar() is null) throw new InvalidOperationException("ID reutilizado.");
            return false;
        }

        cmd.CommandText = "INSERT INTO saida(id,corpo) VALUES ($id,$corpo)";
        cmd.Parameters.AddWithValue("$corpo", JsonSerializer.Serialize(new Evento(1, aviso)));
        if (cmd.ExecuteNonQuery() != 1) throw new InvalidOperationException("Saída ausente.");
        tx.Commit();
        return true;
    }

    public Pendente? Proximo()
    {
        using var db = Abrir();
        using var cmd = db.CreateCommand();
        cmd.CommandText = "SELECT id,corpo FROM saida WHERE publicado=0 ORDER BY rowid LIMIT 1";
        using var linha = cmd.ExecuteReader();
        return linha.Read() ? new Pendente(Guid.Parse(linha.GetString(0)), linha.GetString(1)) : null;
    }

    public void Marcar(Guid id)
    {
        using var db = Abrir();
        using var cmd = db.CreateCommand();
        cmd.CommandText = "UPDATE saida SET publicado=1 WHERE id=$id";
        cmd.Parameters.AddWithValue("$id", id.ToString());
        if (cmd.ExecuteNonQuery() != 1) throw new InvalidOperationException("Pedido ausente.");
    }
}
