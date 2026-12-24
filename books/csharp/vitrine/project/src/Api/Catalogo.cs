using Npgsql;

public sealed class Catalogo(NpgsqlDataSource fonte, Sinais? sinais = null, Edicao? edicao = null) : IBusca
{
    public static NpgsqlDataSource Abrir(string banco, int limite = 8) =>
        NpgsqlDataSource.Create(new NpgsqlConnectionStringBuilder
        {
            Host = "db", Username = "aluno", Database = banco, MaxPoolSize = limite,
            Password = Environment.GetEnvironmentVariable("BANCO_CHAVE"),
            Timeout = 4, CommandTimeout = 3
        }.ConnectionString);

    public async Task<Item[]> Ler(int loja, CancellationToken ct)
    {
        await using var conexao = await Sinais.Etapa(sinais, "banco.abrir", ct,
            async () => await fonte.OpenConnectionAsync(ct));
        return await Sinais.Etapa(sinais, "banco.ler", ct, () => Consultar(conexao, loja, ct));
    }

    private async Task<Item[]> Consultar(NpgsqlConnection conexao, int loja, CancellationToken ct)
    {
        await using var cmd = conexao.CreateCommand();
        var formato = edicao ?? new Edicao(false);
        cmd.CommandText = $"""
            SELECT {formato.Colunas} FROM produto
            WHERE loja = $1 ORDER BY codigo LIMIT 5
            """;
        cmd.Parameters.AddWithValue(loja);
        await using var linhas = await cmd.ExecuteReaderAsync(ct);
        var itens = new List<Item>(5);
        while (await linhas.ReadAsync(ct))
            itens.Add(new Item(linhas.GetInt32(0), linhas.GetInt32(1))
            {
                Revisao = formato.Nova ? linhas.GetInt32(2) : null
            });
        return itens.ToArray();
    }
}
