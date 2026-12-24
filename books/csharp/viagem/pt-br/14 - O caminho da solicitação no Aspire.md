# 14. O caminho da solicitação no Aspire

A agência diz que esperou a pousada. A pousada diz que respondeu rápido. Ao abrir os registros, o plantão encontra uma dúzia de consultas de quarto no mesmo segundo. Qual delas fazia parte daquele atendimento?

O identificador V7 atravessa o processo comercial inteiro. Um atendimento pode ter várias tentativas de consultar V7. Queremos também reconhecer quais trechos pertencem a uma execução e quem chamou quem.

## Continue com dois identificadores

Um rastro, ou *trace*, reúne operações relacionadas. Cada trecho medido recebe o nome de *span*. Em .NET usamos `Activity` para representá-lo. O [modelo de rastreamento distribuído do .NET](https://learn.microsoft.com/en-us/dotnet/core/diagnostics/distributed-tracing-concepts) distingue o identificador compartilhado do rastro e o identificador de cada trecho. O filho referencia o trecho do pai. Com os três valores conseguimos relacionar o atendimento e a consulta.

Em `aulas/14.cs` crie duas atividades controladas. A raiz representa a montagem do pacote. A segunda representa o pedido ao hotel. Deixe a relação explícita para conseguir quebrá-la na prova. O exemplo simula a propagação na mesma aplicação. Em processos separados, a instrumentação HTTP pode transportar o contexto entre as duas pontas. Para uma mensagem, combine o transporte desse contexto nas propriedades com a correlação comercial no corpo.

```csharp
using OpenTelemetry;
using OpenTelemetry.Exporter;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

static partial class Viagem
{
    sealed class Entrega(Action recebido) : DelegatingHandler(new HttpClientHandler())
    {
        protected override HttpResponseMessage Send(HttpRequestMessage req, CancellationToken ct)
        {
            var r = base.Send(req, ct);
            if (r.IsSuccessStatusCode) recebido();
            return r;
        }
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage req, CancellationToken ct)
        {
            var r = await base.SendAsync(req, ct);
            if (r.IsSuccessStatusCode) recebido();
            return r;
        }
    }

    public static Task Aula14(bool erro, string[] args)
    {
        int aceitas = 0;
        using var fonte = new ActivitySource("Viagem.Agencia");
        using var provedor = Sdk.CreateTracerProviderBuilder()
            .SetResourceBuilder(ResourceBuilder.CreateDefault().AddService("agencia"))
            .AddSource(fonte.Name)
            .AddOtlpExporter(op =>
            {
                op.Endpoint = new Uri("http://painel:18890/v1/traces");
                op.Protocol = OtlpExportProtocol.HttpProtobuf;
                op.HttpClientFactory = () => new HttpClient(new Entrega(() => Interlocked.Increment(ref aceitas)));
            }).Build();
        bool ligado;
        ActivityTraceId rastro;
        using (var raiz = fonte.StartActivity("montar pacote")!)
        {
            rastro = raiz.TraceId;
            var pai = erro ? new ActivityContext(ActivityTraceId.CreateRandom(), ActivitySpanId.CreateRandom(),
                ActivityTraceFlags.Recorded) : raiz.Context;
            using var reserva = fonte.StartActivity("consultar quarto", ActivityKind.Client, pai)!;
            Console.WriteLine($"raiz={raiz.SpanId} consulta={reserva.TraceId} pai={reserva.ParentSpanId}");
            ligado = reserva.TraceId == raiz.TraceId && reserva.ParentSpanId == raiz.SpanId;
        }
        if (!provedor.ForceFlush(15000) || aceitas == 0) throw new Exception("sem resposta OTLP");
        Console.WriteLine($"rastro={rastro} respostas OTLP com sucesso={aceitas} relação válida={ligado}");
        Exigir(ligado, "rastro partido");
        return Task.CompletedTask;
    }
}
```

O [exportador OpenTelemetry](https://opentelemetry.io/docs/languages/dotnet/exporters/) reúne as operações encerradas e as envia pelo protocolo OTLP. O endereço `painel` vem do Compose. A porta 18890 recebe Protobuf por HTTP. `ForceFlush` dá ao exportador a chance de drenar a fila antes de a aplicação curta encerrar. Contamos também os retornos HTTP de sucesso porque terminar o envio local não prova sozinho o recebimento. A versão da bancada usa `Send` nesse percurso. Interceptar apenas `SendAsync` faria o contador ficar zerado mesmo com o painel recebendo dados.

```bash
docker compose run --rm -T dev bash montar 14 aula
docker compose run --rm -T dev bash montar 14 erro

./m aula 14
./m erro 14
docker compose run --rm -T dev bash validar 14
```

Procure `respostas OTLP com sucesso=1 relação válida=True` e anote o identificador em `rastro`. O número conta respostas HTTP bem-sucedidas e pode variar com os lotes. Para saber quais operações ficaram visíveis, confira o rastro no painel. No caminho defeituoso o painel ainda pode aceitar tudo. Um pai inventado deixa a consulta fora da história que deveria explicar.

## Abra o painel do Aspire

O [Aspire Dashboard independente](https://aspire.dev/dashboard/standalone/) permite olhar os sinais sem instalar a CLI no computador. O Docker Compose organiza os processos deste livro. Em uma solução com [AppHost](https://aspire.dev/app-host/overview/), o modelo da aplicação descreve recursos, relações e configuração de execução. Aqui queremos enxergar especificamente o que chega ao painel por uma porta de ingestão.

```bash
docker compose -f compose.yaml -f painel.yaml run --rm -T dev bash montar 14 aula
./m painel
```

Escolha uma das duas formas. Abra [o painel local](http://127.0.0.1:18888/traces), entre em *Traces*, escolha `agencia` e abra `montar pacote`. Para distinguir tentativas com o mesmo nome, compare o identificador do rastro com o impresso na execução pelo comando do painel. Expanda a operação e procure `consultar quarto`. Cada barra ocupa o intervalo de vida da atividade. As durações deste ensaio são sintéticas. Para medir a resposta real, coloque a atividade ao redor da chamada e inclua o servidor remoto com instrumentação própria.

Compare `rastro` com `consulta` e `raiz` com `pai` na saída. Quando os valores do primeiro par coincidem, as operações pertencem ao mesmo rastro. Se `raiz` e `pai` também coincidem, a consulta é filha direta da montagem. O identificador do rastro distingue execuções. A mesma viagem pode aparecer em várias delas. Para ver o corte, ainda com o painel local, execute `docker compose -f compose.yaml -f painel.yaml run --rm -T dev bash montar 14 erro`. Espere `FALHA 14 rastro partido`. Procure separadamente os identificadores de `rastro` e `consulta` desta última execução. Se o painel não mostrar um deles, use os valores impressos para conferir a relação que o programa criou.

O arquivo `painel.yaml` adiciona uma rede para a interface e publica a porta somente no endereço local. Se houver colisão de sub-rede, escolha um intervalo livre e configure `TELA_REDE` antes de usar o atalho. O laboratório usa acesso anônimo e dados fictícios. Execute em computador de confiança, sem credenciais ou dados reais. Usar outra configuração do Compose pode recriar o painel e apagar esse histórico temporário. Confira os rastros antes de seguir e encerre com `docker compose -f compose.yaml -f painel.yaml down` ou `./m down`.

Um rastro ajuda a explicar uma tentativa observada. A ausência de um rastro pode decorrer de perda na exportação ou de amostragem. Para saber se Nina continua esperando, vamos voltar à fonte de estado da agência.

---

[Uma segunda tentativa em outro processo](13%20-%20Uma%20segunda%20tentativa%20em%20outro%20processo.md) · [Sumário](Sum%C3%A1rio.md) · [O que o plantão precisa distinguir](15%20-%20O%20que%20o%20plant%C3%A3o%20precisa%20distinguir.md)
