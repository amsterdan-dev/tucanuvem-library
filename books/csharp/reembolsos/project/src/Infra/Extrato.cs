namespace Infra;

public sealed record LinhaExtrato(int Codigo, int Centavos, string? Canal);

public sealed class Extrato(Banco banco)
{
    public IReadOnlyList<LinhaExtrato> Listar(string pessoa)
    {
        using var db = banco.Abrir();
        using var cmd = db.CreateCommand();
        cmd.CommandText = """
            SELECT p.codigo, p.centavos, a.canal
            FROM pagamentos p JOIN despesas d ON d.codigo=p.codigo
            LEFT JOIN auditoria a ON a.codigo=p.codigo
            WHERE d.titular=$pessoa
            ORDER BY p.codigo
            """;
        cmd.Parameters.AddWithValue("$pessoa", pessoa);
        using var linhas = cmd.ExecuteReader();
        var itens = new List<LinhaExtrato>();
        while (linhas.Read())
            itens.Add(new(linhas.GetInt32(0), linhas.GetInt32(1),
                linhas.IsDBNull(2) ? null : linhas.GetString(2)));
        return itens;
    }
}
