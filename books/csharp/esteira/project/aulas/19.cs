static partial class Esteira
{
    static async Task<string> CriarArquivo(string caminho, int linhas)
    {
        await using (var saida = new StreamWriter(caminho, false, new System.Text.UTF8Encoding(false), 65536))
        {
            saida.NewLine = "\n";
            foreach (var linha in Gerar(linhas, 511))
            {
                if (saida.Encoding.GetByteCount(linha) != 511 || linha.Contains('\n') || linha.Contains('\r'))
                    throw new Exception("largura da linha");
                saida.WriteLine(linha);
            }
        }
        if (new FileInfo(caminho).Length != 512L * linhas) throw new Exception("largura");
        await using var entrada = File.OpenRead(caminho);
        return Convert.ToHexString(await System.Security.Cryptography.SHA256.HashDataAsync(entrada));
    }

    sealed class EntradaMedida(TextReader fonte) : TextReader
    {
        int lidas;
        public int Lidas => Volatile.Read(ref lidas);

        public override async ValueTask<string?> ReadLineAsync(CancellationToken token)
        {
            string? linha = await fonte.ReadLineAsync(token);
            if (linha != null) Interlocked.Increment(ref lidas);
            return linha;
        }

        public override Task<string> ReadToEndAsync() => ReadToEndAsync(default);
        public override async Task<string> ReadToEndAsync(CancellationToken token)
        {
            string resto = await fonte.ReadToEndAsync(token);
            Interlocked.Add(ref lidas, resto.Count(c => c == '\n'));
            return resto;
        }
    }

    static async Task<long> Medir(NpgsqlConnection db, string arquivo, string origem, int linhas,
                            bool reter, int atraso)
    {
        await using var app = Servidor();
        await app.StartAsync();
        using var cliente = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        async Task<double> Pulso()
        {
            var relogio = Stopwatch.StartNew();
            using var resposta = await cliente.GetAsync("/vivo");
            resposta.EnsureSuccessStatusCode();
            return relogio.Elapsed.TotalMilliseconds;
        }
        await Pulso();
        List<double> tempos = [];
        int coletas = GC.CollectionCount(2);
        long bytes = GC.GetTotalAllocatedBytes();
        var total = Stopwatch.StartNew();
        long adiantado = 0;
        int primeira = 0;
        TimeSpan importacao = default;
        async Task Trabalho()
        {
            using var leitor = File.OpenText(arquivo);
            using var entrada = new EntradaMedida(leitor);
            using var copia = reter ? new StringReader(await entrada.ReadToEndAsync()) : null;
            adiantado = leitor.BaseStream.Position;
            await Importar(db, 19, origem, (TextReader?)copia ?? entrada, default, marco =>
            {
                if (marco == Tamanho) primeira = entrada.Lidas;
            }, atraso: atraso);
            importacao = total.Elapsed;
            GC.KeepAlive(copia);
        }
        var trabalho = Trabalho();
        do
        {
            tempos.Add(await Pulso());
            await Task.Delay(5);
        } while (!trabalho.IsCompleted);
        await trabalho;
        total.Stop();
        using var processo = Process.GetCurrentProcess();
        tempos.Sort();
        int indice = (int)Math.Ceiling(tempos.Count * 0.95) - 1;
        long gravadas = await Contar(db, 19);
        Console.WriteLine($"linhas={gravadas} linhas/s={linhas / importacao.TotalSeconds:F0} " +
            $"importaçãoMs={importacao.TotalMilliseconds:F2} observaçãoMs={total.Elapsed.TotalMilliseconds:F2} " +
            $"amostras={tempos.Count} p95ms={tempos[indice]:F2} picoMiB={processo.PeakWorkingSet64 >> 20} " +
            $"alocadosMiB={(GC.GetTotalAllocatedBytes() - bytes) >> 20} gen2={GC.CollectionCount(2) - coletas}");
        if (gravadas != linhas) throw new Exception("resultado incompleto");
        Console.WriteLine($"bytes antes da primeira oferta={adiantado}");
        Console.WriteLine($"linhas lidas na primeira confirmação={primeira}");
        if (adiantado == 512L * linhas && primeira != linhas)
            throw new Exception("contagem da fonte");
        Exigir(primeira >= Tamanho && primeira <= 4 * Tamanho && primeira < linhas, "leitura integral");
        return adiantado;
    }

    public static async Task Aula19(bool erro, string[] args)
    {
        await using var db = await Abrir();
        await Preparar(db);
        const int linhas = 24576;
        string caminho = Path.Combine(Pasta, "ensaio.txt");
        string origem = await CriarArquivo(caminho, linhas);
        long adiantado = await Medir(db, caminho, origem, linhas, erro, 40);
        Exigir(adiantado < 512L * linhas, "leitura integral");
    }
}
