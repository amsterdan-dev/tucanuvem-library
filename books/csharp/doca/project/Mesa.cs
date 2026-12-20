public abstract class Etapa(int numero, string esperado, string defeito)
{
    public int Numero => numero;
    public string Esperado => esperado;
    public string Defeito => defeito;
    public virtual int[] Substitui => [];
    public virtual string Sql => "";
    public virtual void Mapear(WebApplication app, Banco db) { }
    public abstract Task<string> Medir(Mesa mesa, bool risco);
}

public sealed record Mesa(HttpClient Http, Banco Db)
{
    public async Task<int> Post(string rota, object pedido)
    {
        using var resposta = await Http.PostAsJsonAsync(rota, pedido);
        return (int)resposta.StatusCode;
    }
    public static void Exigir(bool condicao, string contexto)
    {
        if (!condicao) throw new InvalidOperationException(contexto);
    }
}

public sealed class Banco(NpgsqlDataSource fonte)
{
    public ValueTask<NpgsqlConnection> Abrir() => fonte.OpenConnectionAsync();

    public static NpgsqlCommand Comando(NpgsqlConnection c, string sql, params object[] dados)
    {
        var cmd = new NpgsqlCommand(sql, c);
        foreach (var valor in dados)
            cmd.Parameters.Add(new NpgsqlParameter { Value = valor });
        return cmd;
    }

    public async Task<int> Mudar(string sql, params object[] dados)
    {
        await using var c = await Abrir();
        await using var cmd = Comando(c, sql, dados);
        return await cmd.ExecuteNonQueryAsync();
    }

    public async Task<string> Ler(string sql, params object[] dados)
    {
        await using var c = await Abrir();
        await using var cmd = Comando(c, sql, dados);
        return (await cmd.ExecuteScalarAsync())?.ToString() ?? "-";
    }
}
