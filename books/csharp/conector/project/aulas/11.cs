static partial class Conector
{
    static async Task<int?> Assumir(int id, DateTime agora)
    {
        await using var db = await Abrir();
        return await AssumirNaConexao(db, id, agora);
    }

    static async Task<int?> AssumirNaConexao(NpgsqlConnection db, int id, DateTime agora)
    {
        const string sql = """
            UPDATE pedidos SET geracao=geracao+1, ate=$2::timestamptz + interval '30 seconds'
            WHERE id=$1 AND caixa=7 AND progresso < 100 AND (ate IS NULL OR ate <= $2)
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
        await using var esquerda = await Abrir();
        await using var direita = await Abrir();
        var limite = inicio.AddSeconds(30);
        var disputa = await Task.WhenAll(AssumirNaConexao(esquerda, id, limite),
                                         AssumirNaConexao(direita, id, limite));
        int b = disputa.Single(valor => valor.HasValue)!.Value;
        if (b != a + 1) throw new Exception("salto de geração");
        bool atrasado = await Avancar(id, 100, a, erro);
        Console.WriteLine($"antigo={a} novo={b} aceitouAntigo={atrasado}");
        Exigir(!atrasado && (await Andamento(id))?.Percentual == 50, "trabalhador vencido");
        if (!await Avancar(id, 100, b) || (await Andamento(id))?.Percentual != 100)
            throw new Exception("sucessor");

        int semDiario = (await Guardar("padaria", "C", 9))!.Value;
        if (await Assumir(semDiario, inicio) != null)
            throw new Exception("concessão sem diário");
        int semSucessor = (await Guardar("padaria", "B", 7))!.Value;
        int unico = (await Assumir(semSucessor, inicio))!.Value;
        // O mesmo relógio da aula já chegou a 12h00min30s, mas ninguém assumiu B.
        if (!await Avancar(semSucessor, 100, unico) ||
            await Assumir(semSucessor, inicio.AddSeconds(31)) != null)
            throw new Exception("escrita sem sucessor");
    }
}
