# 14. Dois limites para o mesmo painel

Uma escola quer a menor oferta com frete e um resumo dos pacotes que cabem no orçamento. A equipe tem um contrato com as livrarias que permite duas consultas simultâneas no conjunto das três. Para preservar o restante do serviço, também decidiu permitir um único cálculo de pacotes por vez. Onde você colocaria o semáforo?

Se colocar uma vaga única na porta do painel, a segunda escola nem conseguirá consultar preços enquanto a primeira calcula. Se colocar duas vagas ao redor de tudo, poderá começar dois cálculos juntos. As duas decisões erram por atribuir um único custo a um pedido que atravessa fases diferentes.

## Dois tipos de espera

Faça uma linha para cada pedido. Marque três segmentos curtos para as visitas às lojas e um retângulo para o cálculo. Agora arraste o segundo pedido para começar durante o retângulo do primeiro. Há capacidade de rede livre? Sim. Há capacidade de cálculo? Ainda não. Neste contrato aceitamos esperar pela rede e recusamos imediatamente um cálculo que não pode começar.

O `CancellationToken` recebido pela rota deve alcançar tanto a entrada na fila de rede quanto a consulta em andamento. Acrescente um parâmetro opcional ao método do capítulo 3. Os exercícios antigos continuam usando o valor padrão.

**Em `Radar/Cotacao.cs`, substitua**

```csharp
    public static async Task<Oferta> Ler(HttpClient cliente, string loja)
    {
        Console.WriteLine($"pedi {loja}");
        var oferta = await cliente.GetFromJsonAsync<Oferta>("/ofertas/" + loja);
```

**Por**

```csharp
    public static async Task<Oferta> Ler(HttpClient cliente, string loja, CancellationToken ct = default)
    {
        Console.WriteLine($"pedi {loja}");
        var oferta = await cliente.GetFromJsonAsync<Oferta>("/ofertas/" + loja, ct);
```

A aplicação de laboratório terá dois servidores. O primeiro representa as livrarias, o segundo serve o painel. Cada um ganha uma porta de loopback escolhida pelo sistema. O cliente recebido em `ComLojas` aponta para as ofertas. O que a segunda `Bancada` entrega à prova aponta para o painel. Se você trocar os dois, chegará a uma rota inexistente.

## Como provar a sobreposição sem depender da velocidade

Queremos manter a primeira vaga de cálculo ocupada enquanto o segundo pedido chega. Calcular oito combinações seria rápido demais para depender do relógio. Depois de adquirir a vaga, a primeira chamada avisa que entrou e espera uma autorização da prova. A chamada seguinte passa direto por esse ponto se conseguir entrar. Nenhuma das duas prende uma thread enquanto o portão está fechado.

**Arquivo `Radar/Painel.cs`**

```csharp
sealed class Painel(HttpClient origem, int calculos, Func<CancellationToken, Task> aposAdmissao)
    : IDisposable
{
    readonly Portaria rede = new(2);
    int consultas, execucoes;
    readonly SemaphoreSlim cpu = new(calculos, calculos);

    async Task<Oferta> Consultar(string loja, CancellationToken ct)
    {
        Oferta? oferta = null;
        await rede.Usar(async () => oferta = await Cotacao.Ler(origem, loja, ct), ct);
        Interlocked.Increment(ref consultas);
        return oferta!;
    }

    Resumo Calcular()
    {
        Interlocked.Increment(ref execucoes);
        return Pacotes.Contar(2, 0, 2);
    }

    public async Task<IResult> Atender(CancellationToken ct)
    {
        var ofertas = await Task.WhenAll(Cotacao.Lojas.Select(l => Consultar(l, ct)));
        if (Cotacao.Escolher(ofertas) != 0) return Results.StatusCode(502);
        if (!await cpu.WaitAsync(0, ct)) return Results.StatusCode(503);
        try
        {
            await aposAdmissao(ct);
            ct.ThrowIfCancellationRequested();
            var lote = Calcular();
            return Results.Ok(new Boletim(ofertas.Min(o => o.Total), lote));
        }
        finally { cpu.Release(); }
    }

    public bool Conferir()
    {
        Console.WriteLine($"rede={rede.Livres} cálculo={cpu.CurrentCount}");
        return rede.Livres == 2 && cpu.CurrentCount == calculos;
    }

    public void Dispose()
    {
        cpu.Dispose();
        rede.Dispose();
    }

    public static Task<int> ComLojas(Func<HttpClient, Task<int>> prova) =>
        Bancada.Rodar(app =>
        {
            app.MapGet("/ofertas/{loja}", IResult (string loja) => loja switch
            {
                "Norte" => Results.Ok(new Oferta(loja, 3400, 900)),
                "Sul" => Results.Ok(new Oferta(loja, 3800, 200)),
                "Leste" => Results.Ok(new Oferta(loja, 4100, 0)),
                _ => Results.NotFound()
            });
        }, prova);

    public static Task<int> Provar(bool exceder) => ComLojas(async origem =>
    {
        if (!await VitrinePausada.Medir()) return 33;
        var dentro = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var abrir = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        Task Pausa(CancellationToken ct) =>
            dentro.TrySetResult() ? abrir.Task.WaitAsync(ct) : Task.CompletedTask;

        using var painel = new Painel(origem, exceder ? 2 : 1, Pausa);
        return await Bancada.Rodar(app =>
        {
            app.MapGet("/painel", (CancellationToken ct) => painel.Atender(ct));
        }, async cliente =>
        {
            var primeiro = Boletim.Pedir(cliente, "/painel");
            int segundo;
            try
            {
                await dentro.Task.WaitAsync(TimeSpan.FromSeconds(5));
                segundo = await Boletim.Pedir(cliente, "/painel");
            }
            catch
            {
                abrir.TrySetResult();
                await Boletim.Drenar(primeiro);
                throw;
            }
            abrir.TrySetResult();
            int inicial = await primeiro;
            int depois = await Boletim.Pedir(cliente, "/painel");
            Console.WriteLine($"primeiro={inicial} segundo={segundo} depois={depois}");
            Console.WriteLine($"consultas concluídas={painel.consultas}");
            Console.WriteLine($"cálculos executados={painel.execucoes}");
            if (!painel.Conferir() || inicial != 200 || depois != 200 || painel.consultas != 9 ||
                painel.execucoes != (exceder ? 3 : 2))
                return 33;
            return segundo switch { 503 => 0, 200 => 32, _ => 33 };
        });
    });
}

record Boletim(int Entregue, Resumo Lote)
{
    public static async Task Drenar(params Task?[] pedidos)
    {
        foreach (var pedido in pedidos)
        {
            if (pedido is null) continue;
            try { await pedido; }
            catch (Exception erro)
            {
                Console.Error.WriteLine($"Pedido aguardado na limpeza: {erro.Message}");
            }
        }
    }

    public static async Task<int> Pedir(HttpClient cliente, string rota)
    {
        using var resposta = await cliente.GetAsync(rota);
        if (resposta.IsSuccessStatusCode)
        {
            var lido = await resposta.Content.ReadFromJsonAsync<Boletim>();
            if (lido != new Boletim(4000, new Resumo(8, 7, 37800)))
                throw new InvalidDataException("Boletim incorreto");
        }
        return (int)resposta.StatusCode;
    }
}

sealed class VitrinePausada : HttpMessageHandler
{
    public readonly TaskCompletionSource Abrir =
        new(TaskCreationOptions.RunContinuationsAsynchronously);
    public int Entraram;
    public int Canceladas;
    public string? Amostra;

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage pedido, CancellationToken ct)
    {
        Interlocked.Increment(ref Entraram);
        using var aviso = ct.Register(() => Interlocked.Increment(ref Canceladas));
        // Só a bancada abre o portão. A contagem vem antes de devolver as vagas.
        await Abrir.Task;
        ct.ThrowIfCancellationRequested();
        var nome = pedido.RequestUri!.Segments[^1];
        string json = Amostra ?? System.Text.Json.JsonSerializer.Serialize(
            new { loja = nome, livro = 4100, frete = 0 });
        return new HttpResponseMessage(System.Net.HttpStatusCode.OK)
        {
            Content = new StringContent(json, System.Text.Encoding.UTF8, "application/json")
        };
    }

    public static async Task<bool> Medir()
    {
        var loja = new VitrinePausada();
        using var cliente = new HttpClient(loja) { BaseAddress = new Uri("http://bancada/") };
        using var painel = new Painel(cliente, 1, _ => Task.CompletedTask);
        using var saida = new CancellationTokenSource();
        var a = painel.Atender(saida.Token);
        var b = painel.Atender(saida.Token);
        int durante = loja.Entraram;
        saida.Cancel();
        int avisos = loja.Canceladas;
        loja.Abrir.TrySetResult();
        var dupla = Task.WhenAll(a, b);
        try { await dupla; }
        catch (OperationCanceledException) when (dupla.IsCanceled) { }
        Console.WriteLine($"em voo={durante} avisos={avisos} iniciadas={loja.Entraram}");
        if (durante != 2 || avisos != 2 || loja.Entraram != 2 ||
            !a.IsCanceled || !b.IsCanceled || !painel.Conferir()) return false;

        async Task<Oferta> Ler() => await Cotacao.Ler(cliente, "Leste");
        if ((await Ler()).Total != 4100) return false;
        loja.Amostra = """{"loja":"Leste","livro":4100}""";
        try { await Ler(); return false; }
        catch (System.Text.Json.JsonException) { }
        loja.Amostra = """{"loja":"Leste","livro":2147483647,"frete":1}""";
        try { await Ler(); return false; }
        catch (OverflowException) { }
        Console.WriteLine("Frete zero aceito, ausência e estouro recusados");
        return true;
    }
}
```

Siga um pedido por dentro.

1. `Task.WhenAll` percorre as lojas. Cada `Consultar` usa a mesma portaria, guardada no painel que todas as requisições compartilham. Há uma variável de oferta por chamada. O retorno de `Usar` garante que uma consulta bem-sucedida já atribuiu seu resultado. Uma falha se propaga.
2. As permissões de rede voltam à portaria ao fim de cada consulta. Nenhuma permanece com o pedido enquanto ele tenta adquirir a próxima vaga. O painel reutiliza a conferência de Sul por 4000, específica destes dados de teste. Em um serviço com preços variáveis, separe a escolha comercial dessa asserção da bancada.
3. `WaitAsync(0, ct)` pergunta se dá para entrar agora. Se a resposta for negativa, devolvemos 503 antes do `try`. Um `finally` em volta da tentativa inteira poderia devolver uma vaga que não obtivemos.
4. Depois da admissão, há uma última oportunidade de observar o cancelamento. O cálculo pequeno é síncrono. Um cancelamento no meio de um lote grande exigiria pontos de verificação dentro da rotina. A permissão é devolvida ao produzir o resultado, antes de o ASP.NET Core terminar de escrever o corpo na rede.

## Duas vagas no fim provam que só entraram duas pessoas?

Um funcionário pode devolver a chave depois de ter deixado três pessoas passar. O saldo final parece correto. Precisamos olhar **durante** a espera. `VitrinePausada` ocupa o lugar do transporte do `HttpClient`. O endereço `http://bancada/` fica dentro do teste. Nenhum pacote precisa sair do processo.

1. Cada chamada de `Atender` começa a enumerar três consultas. As duas primeiras passam pelo semáforo livre e chegam a `SendAsync` antes de encontrar uma espera pendente. As demais param na entrada. Quando temos as duas tarefas em mãos, já podemos contar quantas entraram. Essa observação depende da ordem do código até o primeiro `await` pendente.
2. Pedimos o cancelamento das duas chamadas. Cada transporte registra um aviso. O portão continua fechado até `Cancel` terminar, para que uma consulta encerrada cedo demais não libere lugar para outra. O resultado esperado é `em voo=2 avisos=2 iniciadas=2`. As quatro consultas restantes devem terminar sem chegar ao transporte. Quando o portão abre, uma delas ainda pode ganhar a vaga antes de sair da fila por cancelamento. A conferência do sinal dentro do `try` da portaria impede o início desse trabalho. Com uma verificação só antes da espera, a mesma prova pode registrar mais de duas consultas iniciadas.
3. Liberamos as tarefas e conferimos o cancelamento das duas e o saldo de vagas. Se alguém esquecer de passar o sinal à rede, o transporte ainda pode responder. Ele usa o nome da loja pedida para que a falha observada seja a ausência de cancelamento. Uma oferta de Leste em resposta a Norte provocaria outro erro e esconderia a causa. Em seguida usamos o cliente já liberado para entregar três cotações de Leste. Só a que declara frete zero pode participar da disputa.

O método `Pedir` comprova o conteúdo dos sucessos. Receber HTTP 200 com uma combinação faltando reprovaria o exercício. O `record` permite comparar os valores lidos do JSON com a amostra do capítulo 2.

**Em `Radar/Program.cs`, substitua**

```csharp
Console.Error.WriteLine("Uso: ambiente [esperado] | pacotes n | fila | pausa pronta|pendente | encontro fila|juntas | paralelo n grau | falhas primeira|todas | cancelar local|usuario|prazo | limite reter|liberar | vaga ler|trocar | caixas ciclo|ordem | pool bloquear|aguardar | canal perder|esperar");
```

**Por**

```csharp
if (args is ["painel", "exceder" or "limitar"])
    return await Painel.Provar(args[1] == "exceder");

Console.Error.WriteLine("Uso: ambiente [esperado] | pacotes n | fila | pausa pronta|pendente | encontro fila|juntas | paralelo n grau | falhas primeira|todas | cancelar local|usuario|prazo | limite reter|liberar | vaga ler|trocar | caixas ciclo|ordem | pool bloquear|aguardar | canal perder|esperar | painel exceder|limitar");
```

## Rode a hipótese mais permissiva primeiro

```bash
# Máquina A
docker compose run --rm -T dev dotnet run --project Radar -c Release -- painel exceder
echo "$?"
docker compose run --rm -T dev dotnet run --project Radar -c Release -- painel limitar
echo "$?"
```

Procure estas linhas no meio das mensagens das três lojas.

```text
primeiro=200 segundo=200 depois=200
rede=2 cálculo=2
32
primeiro=200 segundo=503 depois=200
rede=2 cálculo=1
0
```

O primeiro caso devolveu mais respostas bem-sucedidas. Por que reprovar? O primeiro pedido ainda detinha sua vaga quando o segundo terminou o cálculo. Houve duas admissões sobrepostas, em desacordo com o orçamento. Isso não prova que dois núcleos executaram instruções juntos. Uma das operações estava deliberadamente parada.

Nos dois modos, procure `consultas concluídas=9`. São três visitas por pedido no painel real do ensaio. No segundo caso, a recusa aconteceu depois das consultas. O terceiro pedido comprova recuperação, e os contadores finais verificam se alguma permissão desapareceu. O código 33 pede que você investigue um resultado inesperado antes de interpretar a política.

Uma recusa pode esconder trabalho feito em vão. Procure `cálculos executados=3` no modo `exceder` e `cálculos executados=2` no modo `limitar`. Na cópia de treino, mova `var lote = Calcular();` para logo antes de tentar a vaga de CPU. Repita o modo `limitar`. A sequência 200, 503, 200 ainda parece correta, mas há três cálculos e a prova devolve 33. Devolva a linha ao interior do `try` depois da verificação de cancelamento. Confira dois cálculos e saída zero.

E se o segundo boletim estiver errado? O `catch` abre o portão do primeiro pedido, espera seu término com `Boletim.Drenar` e relança a falha original. Se o primeiro também falhar, a mensagem de limpeza registra o segundo problema. Assim, o cliente continua disponível até observarmos os pedidos iniciados.

**Em `m`, substitua**

```bash
  help) echo "ambiente | pacotes | fila | pausa | encontro | paralelo | falhas | cancelar | limite | vaga | caixas | pool | canal | dotnet | shell | down" ;;
```

**Por**

```bash
  help) echo "ambiente | pacotes | fila | pausa | encontro | paralelo | falhas | cancelar | limite | vaga | caixas | pool | canal | painel | dotnet | shell | down" ;;
  painel) radar painel "$@" ;;
```

```bash
# Máquina A
./m painel exceder
echo "$?"
./m painel limitar
echo "$?"
```

## O que esse limite não cobre

Duas réplicas independentes com a mesma configuração poderiam manter até quatro consultas simultâneas. E uma fila de espera na entrada da rede ainda pode crescer. Para proteger um fornecedor com cota global, considere como dividir o orçamento entre réplicas ou concentrar a admissão. O tamanho da máquina e a quantidade de chamadas autorizadas pelo fornecedor são informações diferentes.

O [significado de 503 no HTTP](https://www.rfc-editor.org/rfc/rfc9110.html#section-15.6.4) permite comunicar indisponibilidade temporária. Se houver uma estimativa defensável, informe quando tentar de novo. Toda repetição deve respeitar o prazo do cliente e considerar se o pedido pode produzir efeitos duplicados. Um temporizador idêntico em mil clientes pode concentrar a próxima onda.

## Sua vez

A feira paga por consulta que o painel faz a uma loja para atender uma escola. As sondas de teste são gratuitas. Na saída aparecem 14 linhas `pedi` por rodada. Quantas pertencem às provas preparatórias e quantas correspondem aos três pedidos das escolas? Usando `consultas concluídas`, quantas consultas foram cobradas nos dois ensaios juntos? Se a escola soubesse da indisponibilidade antes da primeira consulta, quantas chamadas pouparia? Proponha uma mudança e identifique o novo risco.

### Depois da tentativa

Em cada rodada, cinco registros vêm das sondas. Dois exercitam o cancelamento e três conferem as ofertas. Separe-os das três visitas por pedido do painel. Por rodada, o painel recebe três pedidos e consulta as lojas nove vezes. Nas duas rodadas, são seis pedidos ao painel e dezoito consultas cobradas. O pedido que devolveu 503 também fez suas três visitas. Recusar o segundo pedido logo na entrada pouparia três naquela rodada. Adquirir a vaga de cálculo cedo demais, porém, a manteria parada durante a rede. Ler `CurrentCount` antes de consultar também não reserva nada. Outra chamada pode chegar entre a leitura e a tentativa. No plantão final vamos limitar o número de pedidos inteiros em andamento, preservar os limites de cada fase e medir quem consegue atendimento.

[Voltar ao sumário](Sum%C3%A1rio.md)
