using Aplicacao.Solicitacoes;
using Dominio;

namespace Infra;

public sealed class Registro(Banco banco) : IRegistro
{
    public Despesa? Obter(int codigo)
    {
        using var db = banco.Abrir();
        using var cmd = db.CreateCommand();
        cmd.CommandText = """
            SELECT d.titular, d.centavos, p.codigo IS NOT NULL
            FROM despesas d LEFT JOIN pagamentos p ON p.codigo=d.codigo
            WHERE d.codigo=$id
            """;
        cmd.Parameters.AddWithValue("$id", codigo);
        using var leitor = cmd.ExecuteReader();
        return leitor.Read()
            ? new Despesa(codigo, leitor.GetString(0), leitor.GetInt32(1), leitor.GetBoolean(2))
            : null;
    }

    public bool TentarGravar(Lancamento item, string operador, Canal canal)
    {
        using var db = banco.Abrir();
        using var tx = db.BeginTransaction();
        using var cmd = db.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = """
            INSERT INTO pagamentos(codigo, centavos) VALUES ($id, $valor)
            ON CONFLICT(codigo) DO NOTHING
            """;
        cmd.Parameters.AddWithValue("$id", item.Codigo);
        cmd.Parameters.AddWithValue("$valor", item.Centavos);
        if (cmd.ExecuteNonQuery() == 0)
        {
            using var existente = db.CreateCommand();
            existente.Transaction = tx;
            existente.CommandText = "SELECT 1 FROM pagamentos WHERE codigo=$id";
            existente.Parameters.AddWithValue("$id", item.Codigo);
            if (existente.ExecuteScalar() is null) throw new PagamentoAusenteException();
            return false;
        }

        using var trilha = db.CreateCommand();
        trilha.Transaction = tx;
        trilha.CommandText = """
            INSERT INTO auditoria(codigo, operador, canal)
            VALUES ($id, $pessoa, $canal)
            """;
        trilha.Parameters.AddWithValue("$id", item.Codigo);
        trilha.Parameters.AddWithValue("$pessoa", operador);
        trilha.Parameters.AddWithValue("$canal", canal.ToString());
        if (trilha.ExecuteNonQuery() != 1) throw new CarimboAusenteException();
        tx.Commit();
        return true;
    }
}

public sealed class PagamentoAusenteException : Exception { }
public sealed class CarimboAusenteException : Exception { }
