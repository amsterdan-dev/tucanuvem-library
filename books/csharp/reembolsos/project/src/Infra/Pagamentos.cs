using Aplicacao.Comprovantes;
using Dominio;

namespace Infra;

public sealed class Pagamentos(Banco banco) : IFonte
{
    public Lancamento? DoTitular(int codigo, string pessoa)
    {
        using var db = banco.Abrir();
        using var cmd = db.CreateCommand();
        cmd.CommandText = """
            SELECT p.centavos FROM pagamentos p
            JOIN despesas d ON d.codigo=p.codigo
            WHERE p.codigo=$id AND d.titular=$pessoa
            """;
        cmd.Parameters.AddWithValue("$id", codigo);
        cmd.Parameters.AddWithValue("$pessoa", pessoa);
        return cmd.ExecuteScalar() is long valor
            ? new Lancamento(codigo, checked((int)valor)) : null;
    }
}
