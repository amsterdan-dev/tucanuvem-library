using Aplicacao;
using Execucao;
using Microsoft.Data.Sqlite;

namespace Dados;

public sealed class Arquivo(Banco banco) : IAtendimentos
{
    private static void Vincular(SqliteCommand cmd, Estado foto)
    {
        cmd.Parameters.AddWithValue("$id", foto.Id.ToString());
        cmd.Parameters.AddWithValue("$v", foto.Versao);
        cmd.Parameters.AddWithValue("$s", foto.Servico);
        cmd.Parameters.AddWithValue("$c", foto.Centavos);
        cmd.Parameters.AddWithValue("$a", foto.Aceita);
        cmd.Parameters.AddWithValue("$g", foto.Coberta);
    }

    public void Incluir(Estado inicial)
    {
        Leitura.ConferirAbertura(inicial);
        using var db = banco.Abrir();
        using var cmd = db.CreateCommand();
        cmd.CommandText = """
            INSERT INTO casos(id, versao, servico, centavos, aceita, coberta, controle)
            VALUES ($id, $v, $s, $c, $a, $g, 0)
            """;
        Vincular(cmd, inicial);
        cmd.ExecuteNonQuery();
    }

    public Leitura Obter(Guid id)
    {
        using var db = banco.Abrir();
        using var cmd = db.CreateCommand();
        cmd.CommandText = """
            SELECT versao, servico, centavos, aceita, coberta, controle
            FROM casos WHERE id = $id
            """;
        cmd.Parameters.AddWithValue("$id", id.ToString());
        using var row = cmd.ExecuteReader();
        if (!row.Read()) throw new KeyNotFoundException();
        var foto = new Estado(id, row.GetInt32(0), row.GetString(1),
            row.GetInt32(2), row.GetBoolean(3), row.GetBoolean(4));
        return new Leitura(foto, row.GetInt64(5));
    }

    public void Salvar(Leitura anterior, Estado atual, ReparoLiberado? fato)
    {
        anterior.ConferirMudanca(atual, fato);
        using var db = banco.Abrir();
        using var tx = db.BeginTransaction();
        using var cmd = db.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = """
            UPDATE casos SET versao=$v, servico=$s, centavos=$c, aceita=$a, coberta=$g,
                controle=controle+1
            WHERE id=$id AND controle=$anterior
              AND versao=$versao AND servico=$servico AND centavos=$centavos
              AND aceita=$aceita AND coberta=$coberta
            """;
        Vincular(cmd, atual);
        cmd.Parameters.AddWithValue("$anterior", anterior.Controle);
        cmd.Parameters.AddWithValue("$versao", anterior.Foto.Versao);
        cmd.Parameters.AddWithValue("$servico", anterior.Foto.Servico);
        cmd.Parameters.AddWithValue("$centavos", anterior.Foto.Centavos);
        cmd.Parameters.AddWithValue("$aceita", anterior.Foto.Aceita);
        cmd.Parameters.AddWithValue("$coberta", anterior.Foto.Coberta);
        if (cmd.ExecuteNonQuery() != 1) throw new ConflitoDeGravacao();

        if (fato is not null)
        {
            using var inserir = db.CreateCommand();
            inserir.Transaction = tx;
            inserir.CommandText = "INSERT INTO liberacoes(ordem, versao) VALUES ($id, $v)";
            inserir.Parameters.AddWithValue("$id", fato.OrdemId.ToString());
            inserir.Parameters.AddWithValue("$v", fato.Versao);
            inserir.ExecuteNonQuery();
        }
        tx.Commit();
    }
}
