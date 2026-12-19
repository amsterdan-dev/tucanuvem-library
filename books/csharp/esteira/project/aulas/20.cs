static partial class Esteira
{
    static async Task<long> Divergencias(NpgsqlConnection db, int linhas)
    {
        const string sql = """
            SELECT count(*) FROM ofertas WHERE feira=20 AND (
                numero NOT BETWEEN 1 AND $1 OR saldo <> numero % 11
                OR centavos <> CASE WHEN numero % 997 = 0 THEN -1 ELSE 100 + numero % 900 END
                OR aceita <> (numero % 997 <> 0))
            """;
        await using var cmd = new NpgsqlCommand(sql, db);
        cmd.Parameters.AddWithValue(linhas);
        return (long)(await cmd.ExecuteScalarAsync())!;
    }

    public static async Task Aula20(bool erro, string[] args)
    {
        await using var db = await Abrir();
        await Preparar(db);
        int n = args.Contains("escala") ? 10_000_000 : Tamanho * 3 + 5;
        string caminho = Path.Combine(Pasta, "feira.txt");
        string origem = await CriarArquivo(caminho, n);
        using var pedido = new CancellationTokenSource();
        int limite = n == 10_000_000 ? 1_048_576 : Tamanho;
        bool cancelou = false;
        var tempo = Stopwatch.StartNew();
        var parada = new Stopwatch();
        try
        {
            using var entrada = File.OpenText(caminho);
            await Importar(db, 20, origem, entrada, pedido.Token, marco =>
            {
                if (marco == limite) { parada.Start(); pedido.Cancel(); }
            });
        }
        catch (OperationCanceledException) when (pedido.IsCancellationRequested) { cancelou = true; }
        parada.Stop();
        await using var novo = await Abrir();
        int inicio = await Ultima(novo, 20, origem);
        if (!cancelou || inicio != limite || await Contar(novo, 20) != limite)
            throw new Exception("parada inconsistente");
        Console.WriteLine($"parou={inicio} cancelamentoMs={parada.Elapsed.TotalMilliseconds:F2}");
        using (var entrada = File.OpenText(caminho))
            await Importar(novo, 20, origem, entrada, default);
        tempo.Stop();
        using var processo = Process.GetCurrentProcess();
        Console.WriteLine($"segundos={tempo.Elapsed.TotalSeconds:F2} linhas/s={n / tempo.Elapsed.TotalSeconds:F0} " +
                          $"picoMiB={processo.PeakWorkingSet64 >> 20}");
        if (erro)
        {
            await using var adulterar = new NpgsqlCommand(
                "UPDATE ofertas SET centavos=1 WHERE feira=20 AND numero=2", novo);
            await adulterar.ExecuteNonQueryAsync();
        }
        long total = await Contar(novo, 20);
        int ultima = await Ultima(novo, 20, origem);
        long diferentes = await Divergencias(novo, n);
        Console.WriteLine($"linhas={total} marco={ultima} divergências={diferentes}");
        if (ultima != n || total != n) throw new Exception("registro ausente");
        Exigir(diferentes == 0, "conteúdo adulterado");
    }
}
