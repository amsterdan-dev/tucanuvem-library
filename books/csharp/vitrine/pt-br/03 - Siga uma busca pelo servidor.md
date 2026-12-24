# 3. Siga uma busca pelo servidor

O suporte tem a hora aproximada de uma reclamação. Bia encontra centenas de linhas parecidas naquele segundo. Como reunir o que pertence a uma busca sem transformar cada requisição em uma nova série no painel?

## Três perguntas distintas

Um log estruturado registra um acontecimento com campos pesquisáveis. Um histograma distribui medições em intervalos e ajuda a comparar lojas. Um trace reúne operações relacionadas. Chamamos de *span* um intervalo de trabalho dentro dele. Vamos combinar os três sinais. O identificador do trace irá para o log. O histograma só recebe loja e resultado.

Acrescente o suporte ao [OpenTelemetry em .NET](https://opentelemetry.io/docs/languages/dotnet/instrumentation/). O exportador de console facilita estudar a relação entre as chamadas. Vamos ligá-lo sob demanda e deixá-lo desligado durante as comparações de carga.

**Em `src/Api/Api.csproj`, substitua**

```xml
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>
</Project>
```

**Por**

```xml
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="OpenTelemetry.Extensions.Hosting" Version="1.22.0" />
    <PackageReference Include="OpenTelemetry.Exporter.Console" Version="1.22.0" />
    <PackageReference Include="OpenTelemetry.Instrumentation.AspNetCore" Version="1.21.0" />
  </ItemGroup>
</Project>
```

O cronômetro começa quando entramos em `Medir`. O valor inicial de `resultado` conserva as exceções inesperadas como erro. Em um cancelamento solicitado pelo chamador, classificamos a ocorrência e propagamos a exceção. O bloco `finally` registra a duração nos três caminhos.

### Como o painel sabe que a busca falhou?

O suporte procura todos os trechos de uma busca que terminaram com erro. O filtro conhece a palavra portuguesa `resultado`? Só se alguém o tiver ensinado. O [OpenTelemetry recomenda marcar a falha no próprio span](https://opentelemetry.io/docs/specs/semconv/general/recording-errors/). Usaremos [`SetStatus` do .NET](https://learn.microsoft.com/en-us/dotnet/api/system.diagnostics.activity.setstatus?view=net-10.0) e o atributo `error.type` para registrar a classe da exceção. Evitamos copiar a mensagem livre para o trace. Ela pode incluir nomes, endereços e outros dados de um pedido.

A ordem dos dois `catch` traduz uma escolha da loja. Se o chamador desistiu e a operação foi cancelada, guardamos `cancelada` e deixamos o estado padrão `Unset`, também usado no sucesso. O histograma ainda distingue os dois resultados. Se a dependência interromper a leitura por conta própria, sem o sinal de desistência, essa interrupção conta como falha. Em ambos os caminhos `throw;` mantém o erro original para quem chamou. O operador `?.` permite medir a duração mesmo quando não há ouvinte interessado em criar o span.

**Arquivo `src/Api/Sinais.cs`**

```csharp
using System.Diagnostics;
using System.Diagnostics.Metrics;

public sealed class Sinais : IDisposable
{
    public ActivitySource Fonte { get; } = new("Vitrine");
    public Meter Medidor { get; } = new("Vitrine");
    private readonly Histogram<double> duracao;
    private readonly ILogger<Sinais> log;

    public Sinais(ILogger<Sinais> log)
    {
        this.log = log;
        duracao = Medidor.CreateHistogram<double>("busca.ms", "ms");
    }

    public async Task<Item[]> Medir(IBusca busca, int loja, CancellationToken ct)
    {
        var inicio = Stopwatch.GetTimestamp();
        using var atividade = Fonte.StartActivity("catalogo.buscar");
        atividade?.SetTag("loja", loja);
        var resultado = "erro";
        try
        {
            var itens = await busca.Ler(loja, ct);
            resultado = "ok";
            return itens;
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            resultado = "cancelada";
            throw;
        }
        catch (Exception erro)
        {
            atividade?.SetStatus(ActivityStatusCode.Error);
            atividade?.SetTag("error.type", erro.GetType().FullName);
            throw;
        }
        finally
        {
            var ms = Stopwatch.GetElapsedTime(inicio).TotalMilliseconds;
            atividade?.SetTag("resultado", resultado);
            duracao.Record(ms,
                new("loja", loja), new("resultado", resultado));
            log.LogInformation("Busca {Loja} {Resultado} {Ms} ms {TraceId}",
                loja, resultado, ms, Activity.Current?.TraceId);
        }
    }

    public void Dispose()
    {
        Medidor.Dispose();
        Fonte.Dispose();
    }
}
```

Ative logs em JSON. No modo detalhado, a instrumentação do ASP.NET Core cria o intervalo da requisição. `AddSource` seleciona a nossa fonte e `AddMeter` liga o medidor ao exportador. Registre `Sinais` uma vez para reutilizar os instrumentos.

**Em `src/Api/Program.cs`, substitua**

```csharp
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton<IBusca, Amostra>();
var app = builder.Build();

app.MapGet("/busca/{loja:int}", async (int loja, IBusca busca, CancellationToken ct) =>
{
    if (loja is not (1 or 2)) return Results.BadRequest();
    var itens = await busca.Ler(loja, ct);
    return Results.Ok(itens);
});
```

**Por**

```csharp
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;

var builder = WebApplication.CreateBuilder(args);
builder.Logging.ClearProviders();
builder.Logging.AddJsonConsole();
builder.Services.AddSingleton<Sinais>();
if (builder.Configuration.GetValue<bool>("Telemetria"))
{
    builder.Services.AddOpenTelemetry()
        .WithTracing(t => t.AddAspNetCoreInstrumentation().AddSource("Vitrine").AddConsoleExporter())
        .WithMetrics(m => m.AddMeter("Vitrine").AddConsoleExporter());
}
builder.Services.AddSingleton<IBusca, Amostra>();
var app = builder.Build();

app.MapGet("/busca/{loja:int}", async (int loja, IBusca busca, Sinais sinais, CancellationToken ct) =>
{
    if (loja is not (1 or 2)) return Results.BadRequest();
    var itens = await sinais.Medir(busca, loja, ct);
    return Results.Ok(itens);
});
```

O teste instala ouvintes só para a instância que ele criou. A entrada `ok` mede uma busca em cada loja. Verifique a etiqueta `loja` no histograma e no intervalo. Imagine que os dois sempre registrassem 2. O total geral ainda bateria. De qual loja desapareceriam as medições? Examine a medição, o resultado do span encerrado e a propagação das exceções. Um instrumentador que transforma um erro em lista vazia altera o serviço que deveria observar.

**Arquivo `tests/Checks/SinaisTests.cs`**

```csharp
using System.Diagnostics;
using System.Diagnostics.Metrics;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

public class SinaisTests
{
    private sealed class Erro(Exception defeito) : IBusca
    {
        public Task<Item[]> Ler(int loja, CancellationToken ct) => throw defeito;
    }

    [Theory]
    [InlineData("ok")]
    [InlineData("erro")]
    [InlineData("cancelada")]
    public async Task MedeMesmoNaFalha(string esperado)
    {
        await Conferir(esperado, esperado == "erro" ? new IOException() : null);
        if (esperado == "ok") await Conferir(esperado, null, 1);
        if (esperado == "erro")
            await Conferir(esperado, new OperationCanceledException());
    }

    private static async Task Conferir(string esperado, Exception? defeito, int loja = 2)
    {
        using var sinais = new Sinais(NullLogger<Sinais>.Instance);
        using var metricas = new MeterListener();
        var pontos = new List<string>();
        var lojas = new List<int>();
        metricas.InstrumentPublished = (i, m) =>
        {
            if (i.Meter == sinais.Medidor && i.Name == "busca.ms") m.EnableMeasurementEvents(i);
        };
        metricas.SetMeasurementEventCallback<double>((_, ms, tags, _) =>
        {
            Assert.True(ms >= 0);
            Assert.Equal(2, tags.Length);
            foreach (var t in tags)
            {
                if (t.Key == "resultado") pontos.Add((string)t.Value!);
                if (t.Key == "loja") lojas.Add(Assert.IsType<int>(t.Value));
            }
        });
        metricas.Start();
        var spans = new List<Activity>();
        using var ouvinte = new ActivityListener
        {
            ShouldListenTo = fonte => fonte == sinais.Fonte,
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllData,
            ActivityStopped = spans.Add
        };
        ActivitySource.AddActivityListener(ouvinte);
        using var fim = new CancellationTokenSource();
        if (esperado == "cancelada") fim.Cancel();
        IBusca fonte = defeito is not null ? new Erro(defeito) : new Amostra();
        var falha = await Record.ExceptionAsync(() => sinais.Medir(fonte, loja, fim.Token));
        Assert.Equal(esperado == "ok", falha is null);
        Assert.Equal(esperado, Assert.Single(pontos));
        Assert.Equal(loja, Assert.Single(lojas));
        var span = Assert.Single(spans);
        Assert.Equal(loja, span.GetTagItem("loja"));
        Assert.Equal(esperado, span.GetTagItem("resultado"));
        if (esperado == "erro")
        {
            Assert.Same(defeito, falha);
            Assert.Equal(ActivityStatusCode.Error, span.Status);
            Assert.Equal(defeito!.GetType().FullName, span.GetTagItem("error.type"));
            Assert.Null(span.StatusDescription);
        }
        else
        {
            Assert.Equal(ActivityStatusCode.Unset, span.Status);
            Assert.Null(span.GetTagItem("error.type"));
            if (esperado == "cancelada") Assert.IsAssignableFrom<OperationCanceledException>(falha);
        }
    }
}
```

```bash
# Máquina
./m only SinaisTests
./m test
```

Espere 14 casos. A métrica `busca.ms` termina antes da serialização da resposta. Ela exclui parte do pipeline, a rede e o tempo no cliente. Usaremos outra medição para o SLI. As [recomendações para instrumentar métricas](https://learn.microsoft.com/en-us/dotnet/core/diagnostics/metrics-instrumentation) ajudam a avaliar o custo de cada dimensão.

A entrada `erro` faz duas leituras independentes. Na segunda, a fonte lança `OperationCanceledException` com o token do chamador ainda ativo. Retire apenas `when (ct.IsCancellationRequested)` e rode `./m only SinaisTests`. O histograma deve acusar `cancelada` no lugar de `erro`. A exceção sozinha não revela quem desistiu. Restaure o filtro. Ele observa o token ao tratar a exceção e não resolve a ordem de acontecimentos simultâneos.

Antes de abrir o console, remova só a linha com `SetStatus` numa cópia de treino e repita `./m only SinaisTests`. Na entrada `erro`, o histograma e a etiqueta ainda registram o resultado certo, mas o teste deve encontrar `Unset` no lugar de `Error`. Restaure a linha e repita. O teste lê a atividade encerrada dentro do processo. Se o painel externo ainda estiver vazio, investigue a seleção de amostras e o envio dos dados antes de concluir que a loja se recuperou.

## Veja a ligação entre as linhas

Em A, passe uma configuração temporária com `env`. `watch` observa os arquivos montados, `--no-launch-profile` evita depender de configurações do editor e `--urls` define a porta interna.

```bash
# Máquina A
docker compose exec dev env Telemetria=true dotnet watch --project src/Api run --no-launch-profile -- --urls http://0.0.0.0:5590
```

Aguarde o endereço de escuta. Em B, com o mesmo projeto Compose, abra a bancada.

```bash
# Máquina B
./m shell
```

```bash
# dev
curl -fsS http://localhost:5590/busca/2 | jq '.[0]'
exit
```

Espere 2.001 centavos. Compare o `TraceId` do evento de busca com os intervalos `catalogo.buscar` e `GET /busca/{loja:int}`. A exportação de métricas pode levar um intervalo de coleta. Para experimentar a recarga, troque `1000 * loja` por `1100 * loja` em `Busca.cs`, consulte novamente e restaure. Confira 2.201 e depois 2.001. Os símbolos para depuração ficam em `src/Api/bin/Debug/net10.0/Api.pdb`.

Encerre A com Ctrl+C. Para o uso diário, retire `env Telemetria=true` do comando de A. Crie o atalho sem a exportação detalhada.

**Em `m`, substitua**

```bash
        [ "$#" -eq 1 ] || { echo 'Informe uma classe de teste' >&2; exit 2; }
        dev dotnet test --project tests/Checks --filter-class "$1" --minimum-expected-tests 1 ;;
    help|-h|--help)
        cat <<'HELP'
```

**Por**

```bash
        [ "$#" -eq 1 ] || { echo 'Informe uma classe de teste' >&2; exit 2; }
        dev dotnet test --project tests/Checks --filter-class "$1" --minimum-expected-tests 1 ;;
    watch) fixed "$@"; dev dotnet watch --project src/Api run --no-launch-profile -- --urls http://0.0.0.0:5590 ;;
    help|-h|--help)
        cat <<'HELP'
```

**Em `m`, substitua**

```bash
  test [opções]       Executar a suíte em dev
  only Classe         Executar uma classe e exigir pelo menos um teste
HELP
        ;;
```

**Por**

```bash
  test [opções]       Executar a suíte em dev
  only Classe         Executar uma classe e exigir pelo menos um teste
  watch               Acompanhar a API na porta interna 5590
HELP
        ;;
```

```bash
# Máquina A
./m watch
```

Confira a resposta em B e encerre A antes de avançar. Se aparecer aviso sobre o manifesto de recursos estáticos, confirme a recarga na rota de dados. O servidor deste exercício não serve arquivos estáticos.

**Desafio.** Colocar o ID de cada visitante no histograma ajudaria o suporte?

**Resposta comentada.** A quantidade de séries passaria a crescer com os visitantes. Prefira dimensões de conjunto limitado, como as duas lojas deste exercício. Um trace pode investigar uma chamada específica. Em uma operação real, restrinja acesso e retenção e revise quais campos e URLs podem expor dados pessoais.

**A seguir** · [4. O que o banco realmente leu](04%20-%20O%20que%20o%20banco%20realmente%20leu.md)
