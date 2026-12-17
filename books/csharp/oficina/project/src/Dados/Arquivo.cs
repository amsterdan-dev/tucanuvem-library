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
        if (anterior.Foto.Id != atual.Id) throw new ArgumentException(nameof(atual));
        var esperado = !anterior.Foto.Liberada && atual.Liberada
            ? new ReparoLiberado(atual.Id, atual.Versao)
            : null;
        if (esperado != fato) throw new ArgumentException(nameof(fato));
        using var db = banco.Abrir();
        using var tx = db.BeginTransaction();
        using var cmd = db.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = """
            UPDATE casos SET versao=$v, servico=$s, centavos=$c, aceita=$a, coberta=$g,
                controle=controle+1
            WHERE id=$id AND controle=$anterior
            """;
        Vincular(cmd, atual);
        cmd.Parameters.AddWithValue("$anterior", anterior.Controle);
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
