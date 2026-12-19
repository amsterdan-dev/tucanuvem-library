static partial class Conector
{
    static async Task<int?> Assumir(int id, DateTime agora)
    {
        await using var db = await Abrir();
        const string sql = """
            UPDATE pedidos SET geracao=geracao+1, ate=$2::timestamptz + interval '30 seconds'
            WHERE id=$1 AND progresso < 100 AND (ate IS NULL OR ate <= $2)
            RETURNING geracao
            """;
        await using var cmd = new NpgsqlCommand(sql, db);
        cmd.Parameters.AddWithValue(id);
        cmd.Parameters.AddWithValue(agora);
        return (int?)await cmd.ExecuteScalarAsync();
    }

    public static async Task Aula11(bool erro, string[] args)
    {
        await Preparar();
        int id = (await Guardar("padaria", "A", 7))!.Value;
        var inicio = new DateTime(2027, 1, 1, 12, 0, 0, DateTimeKind.Utc);
        int a = (await Assumir(id, inicio))!.Value;
        if (!await Avancar(id, 50, a) || await Assumir(id, inicio.AddSeconds(29)) != null)
            throw new Exception("exclusão");
        int b = (await Assumir(id, inicio.AddSeconds(31)))!.Value;
        bool atrasado = await Avancar(id, 100, a, erro);
        Console.WriteLine($"antigo={a} novo={b} aceitouAntigo={atrasado}");
        Exigir(!atrasado && await Andamento(id) == 50, "trabalhador vencido");
        if (!await Avancar(id, 100, b) || await Andamento(id) != 100)
            throw new Exception("sucessor");
    }
}
