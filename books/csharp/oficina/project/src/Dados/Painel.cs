namespace Dados;

public sealed record Cartao(Guid Ordem, int Versao);

public sealed class Painel(Banco banco)
{
    public int Atualizar()
    {
        using var db = banco.Abrir();
        using var cmd = db.CreateCommand();
        cmd.CommandText = """
            INSERT INTO painel(ordem, versao)
            SELECT ordem, versao FROM liberacoes WHERE true
            ON CONFLICT(ordem) DO NOTHING
            """;
        return cmd.ExecuteNonQuery();
    }

    public IReadOnlyList<Cartao> Ler()
    {
        using var db = banco.Abrir();
        using var cmd = db.CreateCommand();
        cmd.CommandText = "SELECT ordem, versao FROM painel ORDER BY ordem";
        using var row = cmd.ExecuteReader();
        var lista = new List<Cartao>();
        while (row.Read()) lista.Add(new Cartao(Guid.Parse(row.GetString(0)), row.GetInt32(1)));
        return lista;
    }
}
