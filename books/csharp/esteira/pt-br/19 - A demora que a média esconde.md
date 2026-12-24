# 19. A demora que a média esconde

A conferência ficou mais rápida, diz o relatório. Ana responde que o caixa demorou mais para mostrar o preço. É possível os dois estarem certos?

Uma medida conta quantas linhas passaram pela esteira em um segundo. A outra acompanha quanto uma pessoa esperou por uma resposta. Um programa pode aumentar a primeira acumulando trabalho em grandes lotes e alongar justamente as esperas que mais incomodam no balcão.

## Escolha uma carga que permita comparação

Em `aulas/19.cs` produza 24.576 registros de 512 bytes, contando a quebra de linha. São seis lotes de 4.096 e um arquivo de 12 MiB. O conteúdo fica definido pelo número da posição. A geração usa UTF-8 sem marcador inicial, caracteres ASCII e uma única quebra de linha. Antes de medir, valide o tamanho e calcule a identificação do arquivo por leitura progressiva.

O destino receberá um atraso adicional de 40 milissegundos por lote. Esse atraso simula espera, não reproduz todos os efeitos de um disco saturado. Seis lotes em um gravador implicam cerca de 240 milissegundos de espera solicitada. Vamos aproveitar a janela para consultar `/vivo` repetidamente no próprio ASP.NET Core.

```csharp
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
```

## O que o cronômetro inclui

A aplicação faz uma visita inicial para que a primeira abertura da conexão HTTP não domine as medidas. Em seguida inicia a importação. O mesmo cliente faz uma requisição por vez e espera cinco milissegundos entre tentativas. Imagine que a última linha chegue ao banco logo depois de o cliente se deitar para esperar. Quem ainda está trabalhando? Em `importaçãoMs` paramos de contar ao voltar de `Importar`. Essa é a duração que usamos para calcular as linhas por segundo, incluindo a abertura do arquivo. Em `observaçãoMs` contamos até o cliente descobrir que acabou, incluindo a última visita e sua pausa. Troque `Delay(5)` por `Delay(100)` e observe a distância entre as duas marcas. Você mudou também a frequência das sondagens, portanto a diferença varia. Restaure os cinco milissegundos. Gerar os dados, preparar o banco e calcular o identificador ficaram de fora.

Uma espera simulada permite isolar o efeito do destino. Como experimento adicional, troque o último argumento de `Medir` de 40 para 0. Em cada modo, o que muda em `linhas/s`, `importaçãoMs` e `amostras`? Compare também as linhas lidas na primeira confirmação. Remover a espera do destino pode elevar a vazão sem mudar a forma de ler. Com poucas amostras o percentil pode responder a uma só consulta lenta. Esta saída não mede quantos trabalhadores estavam ocupados. Preserve a mesma alteração nos dois modos e restaure o valor original.

```bash
docker compose run --rm -T dev bash montar 19 aula
docker compose run --rm -T dev bash montar 19 erro

./m aula 19
./m erro 19
docker compose run --rm -T dev bash validar 19
```

Observe `bytes antes da primeira oferta`. A posição do arquivo é lida antes de entregar o leitor à importação. Na versão que guarda tudo, os 12.582.912 bytes já passaram pelo leitor. Na versão direta, a posição ainda é zero. Aqui essa posição serve para detectar a materialização antecipada, sem ser usada como recibo de negócio. E se o próprio `Importar` chamar `ReadToEndAsync` antes de começar? A posição inicial ainda seria zero. Por isso o segundo contador observa quantas linhas a fonte já entregou na confirmação das primeiras 4.096. Há seis lotes na entrada. Mesmo com um lote em processamento, dois na fila e outro esperando para entrar, não há motivo para já ter pedido os seis. As duas medições se complementam. A contagem cobre as operações de leitura usadas neste ensaio e não inclui o que o sistema operacional trouxe por antecipação. Uma disputa de milissegundos seria uma péssima prova automática de correção.

Para conferir a origem da contagem, desenhe o caminho da versão que retém tudo. O arquivo passa por `EntradaMedida` antes de virar uma cópia na memória. Contamos as quebras de linha desse arquivo, que tem uma por oferta, inclusive na última linha. Mesmo que o importador tenha percorrido apenas parte da cópia, a fonte já entregou **24.576** linhas. No caminho direto, espere de 4.096 a 16.384 na primeira confirmação. Se o contador ficasse depois da cópia, ele esconderia justamente a leitura que queremos detectar.

## Calcule o percentil

Ordene os tempos do menor ao maior. Com 75 medições, 95% de 75 vale 71,25. Arredondando para cima, escolha a 72ª medida, índice 71 no vetor. Esse é o percentil 95 pelo método usado aqui. Ele mostra um limite alcançado pela grande maioria das observações, sem revelar sozinho quão ruins foram os três últimos tempos.

| Passagem observada | Linhas/s | Amostras | P95 em ms | Pico do processo em MiB | MiB alocados | Coletas de geração 2 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Direta | 53.604 | 75 | 1,25 | 92 | 27 | 1 |
| Com cópia inteira | 46.381 | 88 | 1,08 | 142 | 73 | 3 |
| Direta repetida | 56.699 | 71 | 1,04 | 90 | 27 | 1 |

Nessas execuções, evitar a cópia reduziu o pico e as alocações. O percentil da versão com cópia caiu entre os dois resultados do caminho direto. Seria errado anunciar uma melhora inequívoca de latência. `PeakWorkingSet64` acompanha o pico de memória residente do processo inteiro, inclusive a preparação. `GetTotalAllocatedBytes` soma alocações gerenciadas no intervalo aproximado. Somar esses números seria misturar um pico com o fluxo de trabalho.

## O cliente que deixa de fazer perguntas

Quando uma consulta demora, o cliente espera por ela e deixa de mandar as próximas. Por isso o ensaio pode perder justamente os pedidos que uma fila de clientes independentes faria durante o travamento. A rota mede um sinal de vida, sem consulta de preço ao banco. O cliente divide CPU com o servidor. Registre essas limitações antes de comparar o valor com a experiência de uma loja real.

**Próximo teste.** Para avaliar a tela de fotos de uma loja, crie um cliente em processo separado, agende chegadas em ritmo conhecido e registre atrasos em relação ao instante previsto, inclusive falhas e desistências. Meça a rota que de fato busca as fotos. Para o nosso próximo compromisso falta outra prova. Mesmo com pouca memória, conseguimos sobreviver a uma parada no meio da remessa de dez milhões?

---

[O retrato da memória](18%20-%20O%20retrato%20da%20mem%C3%B3ria.md) · [Sumário](Sum%C3%A1rio.md) · [Dez milhões antes da abertura](20%20-%20Dez%20milh%C3%B5es%20antes%20da%20abertura.md)
