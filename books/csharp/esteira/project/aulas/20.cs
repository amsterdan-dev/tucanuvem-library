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

    static async Task<string[]> Versoes(NpgsqlConnection db)
    {
        await using var cmd = new NpgsqlCommand(
            "SELECT array_agg(xmin::text ORDER BY numero) FROM ofertas WHERE feira=20", db);
        return (string[])(await cmd.ExecuteScalarAsync())!;
    }

    static async Task Retomar(NpgsqlConnection db, string caminho, string origem)
    {
        await using var fonte = File.OpenRead(caminho);
        var atual = await System.Security.Cryptography.SHA256.HashDataAsync(fonte);
        if (Convert.ToHexString(atual) != origem) throw new InvalidDataException("arquivo trocado");
        fonte.Position = 0;
        using var entrada = new StreamReader(fonte);
        await Importar(db, 20, origem, entrada, default);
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
        bool curta = n == Tamanho * 3 + 5;
        string[] prefixo = curta ? await Versoes(novo) : [];
        if (curta)
        {
            string troca = Path.Combine(Pasta, "troca.txt");
            File.Copy(caminho, troca, overwrite: true);
            using (var alterado = File.OpenWrite(troca))
            {
                // Após o primeiro separador, mude só o primeiro algarismo do preço.
                alterado.Position = 512L * inicio + (inicio + 1).ToString().Length + 1;
                alterado.WriteByte((byte)'9');
            }
            try { await Retomar(novo, troca, origem); throw new Exception("aceitou troca"); }
            catch (InvalidDataException e) when (e.Message == "arquivo trocado") {}
            if (await Ultima(novo, 20, origem) != inicio || await Contar(novo, 20) != inicio)
                throw new Exception("gravou a troca");
            Console.WriteLine("troca recusada sem avançar");
        }
        await Retomar(novo, caminho, origem);
        tempo.Stop();
        if (curta)
        {
            var completada = await Versoes(novo);
            if (!prefixo.SequenceEqual(completada.Take(inicio)))
                throw new Exception("prefixo regravado");
            await Retomar(novo, caminho, origem);
            if (!Enumerable.SequenceEqual(completada, await Versoes(novo)))
                throw new Exception("repetição regravou ofertas");
            Console.WriteLine("prefixo preservado e repetição sem regravação");
        }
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
