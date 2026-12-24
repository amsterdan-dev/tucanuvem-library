# 33. Onde foram parar os segundos?

Duas requisições levam cinco segundos. Uma esperou quatro no banco. A outra passou quatro gerando texto. Se o gráfico mostrar só o total, comprar uma máquina para o modelo parece igualmente razoável nas duas. Qual observação mudaria a decisão?

## Três intervalos

Uma atividade mede uma operação identificável. Um histograma agrupa durações. Um contador soma ocorrências. Vamos exportar apenas instrumentos do Resma por OTLP, protocolo do OpenTelemetry. Nenhuma etiqueta receberá nome, pergunta, chave, identificador de cliente ou trecho.

**Em `src/Resma.Web/Resma.Web.csproj`, substitua**

```xml
  </ItemGroup>
```

**Por**

```xml
    <PackageReference Include="OpenTelemetry.Extensions.Hosting" Version="1.22.0" />
    <PackageReference Include="OpenTelemetry.Exporter.OpenTelemetryProtocol" Version="1.22.0" />
  </ItemGroup>
```

**Arquivo `src/Resma.Web/Operacao/Medidas.cs`**

```csharp
using System.Diagnostics;
using System.Diagnostics.Metrics;
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;

public static class Medidas
{
    static readonly ActivitySource Fonte = new("Resma");
    static readonly Meter Medidor = new("Resma");
    static readonly Histogram<double> Tempo = Medidor.CreateHistogram<double>("resma.duracao","ms");
    public static readonly Counter<long> Tokens = Medidor.CreateCounter<long>("resma.tokens");

    public static void Configurar(WebApplicationBuilder b)
    {
        b.Logging.AddFilter("Microsoft.AspNetCore", LogLevel.Warning);
        b.Logging.AddFilter("Microsoft.EntityFrameworkCore", LogLevel.Warning);
        if (b.Configuration["OTEL_EXPORTER_OTLP_ENDPOINT"] == null) return;
        b.Services.AddOpenTelemetry()
            .WithTracing(t => t.AddSource("Resma").AddOtlpExporter())
            .WithMetrics(m => m.AddMeter("Resma").AddOtlpExporter());
    }

    public static async Task<T> Medir<T>(string etapa, Func<Task<T>> executar)
    {
        using var atividade = Fonte.StartActivity(etapa);
        var inicio = Stopwatch.GetTimestamp();
        try { return await executar(); }
        finally { Tempo.Record(Stopwatch.GetElapsedTime(inicio).TotalMilliseconds,
            new KeyValuePair<string,object?>("etapa", etapa)); }
    }
}
```

**Em `src/Resma.Web/Program.cs`, substitua**

```csharp
var builder = WebApplication.CreateBuilder(args);
```

**Por**

```csharp
var builder = WebApplication.CreateBuilder(args);
Medidas.Configurar(builder);
```

**Em `src/Resma.Web/Operacao/Cota.cs`, substitua**

```csharp
            if (!await global.WaitAsync(100, ct)) return Results.StatusCode(429);
            try { return await Espera.Tentar(tarefa, ct); }
```

**Por**

```csharp
            if (!await Medidas.Medir("fila", () => global.WaitAsync(100, ct))) return Results.StatusCode(429);
            try { return await Medidas.Medir("inferência", () => Espera.Tentar(tarefa, ct)); }
```


**Em `src/Resma.Web/Dados/Api.cs`, substitua**

```csharp
            var f = await db.Fichas.FindAsync(s.Empresa, id);
            if (f == null) return Results.NotFound();
            object? resultado = null;
```

**Por**

```csharp
            var f = await Medidas.Medir("ficha", () => db.Fichas.FindAsync(s.Empresa, id).AsTask());
            if (f == null) return Results.NotFound();
            object? resultado = null;
```

**Em `src/Resma.Web/Leitura/Conjunto.cs`, substitua**

```csharp
        if (r.FinishReason != ChatFinishReason.Stop || !r.TryGetResult(out var v) ||
```

**Por**

```csharp
        if (r.Usage?.TotalTokenCount is long total) Medidas.Tokens.Add(total);
        if (r.FinishReason != ChatFinishReason.Stop || !r.TryGetResult(out var v) ||
```

A contagem cobre a leitura de vários itens quando o provedor informa o uso. Ausência de medida não significa zero tokens. O intervalo de inferência inclui transporte e validação. Para distinguir fila interna do Ollama, precisaríamos das medidas do servidor.

**Arquivo `dev/coletor.yaml`**

```yaml
receivers:
  otlp:
    protocols:
      grpc:
        endpoint: 0.0.0.0:4317
exporters:
  debug:
    verbosity: detailed
service:
  pipelines:
    traces:
      receivers: [otlp]
      exporters: [debug]
    metrics:
      receivers: [otlp]
      exporters: [debug]
```

**Em `compose.yaml`, substitua**

```yaml
volumes:
  pesos:
  dados:
```

**Por**

```yaml
  coletor:
    image: otel/opentelemetry-collector-contrib:0.167.0
    profiles: [observar]
    command: ["--config=/etc/observacao.yaml"]
    volumes: ["./dev/coletor.yaml:/etc/observacao.yaml:ro"]
volumes:
  pesos:
  dados:
```

Com o banco e o modelo ativos, pare o web normal. Use `docker compose --profile observar up -d coletor` e `docker compose run --rm --service-ports -e OTEL_EXPORTER_OTLP_ENDPOINT=http://coletor:4317 web`. Em B acompanhe `docker compose logs -f coletor`. Aguarde um intervalo de exportação, que pode levar um minuto.

**Em `m`, substitua**

```bash
  preparar) dc build dev ;;
```

**Por**

```bash
  preparar) dc build dev ;;
  observar)
    dc --profile observar up -d coletor
    dc run --rm --service-ports -e OTEL_EXPORTER_OTLP_ENDPOINT=http://coletor:4317 web ;;
```

Crie uma mensagem com a palavra fictícia SENTINELA734, salve e peça a leitura. Procure essa palavra tanto na saída de A quanto no coletor. Se aparecer, pare e localize a instrumentação antes de usar outro dado. Temporariamente, dentro de `Medir`, logo antes do `try`, ponha `if (etapa == "ficha") await Task.Delay(800);`. Repita com “inferência”. O acréscimo deve trocar de lugar. Retire o atraso. Na retomada use `./m observar`.

**Leia a cauda.** Em vinte medidas ordenadas, a mediana fica entre a décima e a décima primeira. Pelo método do posto superior, o percentil 95 fica na décima nona. Uma chamada fria pode ficar fora de ambos. Mostre também o máximo e o tamanho da amostra. Se cem propostas consumiram dez mil tokens e só cinquenta passaram na revisão, foram duzentos tokens por proposta correta. Não atribua preço monetário a essa razão sem medir o custo do ambiente.

[Sumário](Sum%C3%A1rio.md) · [A versão nova ficou mais convincente](34%20-%20A%20vers%C3%A3o%20nova%20ficou%20mais%20convincente.md)
