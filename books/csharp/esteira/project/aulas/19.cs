static partial class Esteira
{
    static async Task<string> CriarArquivo(string caminho, int linhas)
    {
        await using (var saida = new StreamWriter(caminho, false, new System.Text.UTF8Encoding(false), 65536))
        {
            saida.NewLine = "\n";
            foreach (var linha in Gerar(linhas, 511)) saida.WriteLine(linha);
        }
        if (new FileInfo(caminho).Length != 512L * linhas) throw new Exception("largura");
        await using var entrada = File.OpenRead(caminho);
        return Convert.ToHexString(await System.Security.Cryptography.SHA256.HashDataAsync(entrada));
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
        async Task Trabalho()
        {
            using var leitor = File.OpenText(arquivo);
            using var copia = reter ? new StringReader(await leitor.ReadToEndAsync()) : null;
            adiantado = leitor.BaseStream.Position;
            await Importar(db, 19, origem, (TextReader?)copia ?? leitor, default, atraso: atraso);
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
        Console.WriteLine($"linhas={gravadas} linhas/s={linhas / total.Elapsed.TotalSeconds:F0} " +
            $"amostras={tempos.Count} p95ms={tempos[indice]:F2} picoMiB={processo.PeakWorkingSet64 >> 20} " +
            $"alocadosMiB={(GC.GetTotalAllocatedBytes() - bytes) >> 20} gen2={GC.CollectionCount(2) - coletas}");
        if (gravadas != linhas) throw new Exception("resultado incompleto");
        Console.WriteLine($"bytes antes da primeira oferta={adiantado}");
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
