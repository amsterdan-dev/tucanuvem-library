# 12. Um turno inteiro sem apertar Enter

Nina abre a clínica às sete. Não pode ficar executando `publicar` e `consumir` a cada atendimento. Vamos colocar os dois passos em um processo contínuo e decidir quais sinais permitem saber se ele está trabalhando.

## Uma passagem do laço

Em cada ciclo, tente publicar um item e consultar uma entrega. Em repouso, aguarde 250 ms com o token do serviço. Esse intervalo reduz consultas ociosas. Cada ciclo aguarda o envio anterior. Uma chamada lenta também atrasa a próxima publicação.

Crie um contador de entregas com o resultado como dimensão. Uma atividade descreve o ciclo inteiro e guarda se houve publicação. Uma leitura vazia ainda pode interessar ao diagnóstico de um ciclo individual. Ela não aumenta o número de entregas.

**Arquivo `src/Fluxo/Turno.cs`**

```csharp
using System.Diagnostics;
using System.Diagnostics.Metrics;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Fluxo;

public sealed class Sinais : IDisposable
{
    public Meter Medidor { get; } = new("Avisos");
    public ActivitySource Fonte { get; } = new("Avisos");
    private readonly Counter<long> entregas;

    public Sinais() => entregas = Medidor.CreateCounter<long>("avisos.entregas");

    public void Registrar(string resultado) =>
        entregas.Add(1, new KeyValuePair<string, object?>("resultado", resultado));

    public void Dispose()
    {
        Medidor.Dispose();
        Fonte.Dispose();
    }
}

public sealed class Ciclo(Publicador publicar, Consumidor consumir, Sinais sinais)
{
    public async Task<string> Executar(CancellationToken ct)
    {
        using var atividade = sinais.Fonte.StartActivity("avisos.ciclo");
        var saiu = await publicar.Passo(ct);
        var resultado = await consumir.Passo(ct);
        atividade?.SetTag("publicou", saiu);
        atividade?.SetTag("resultado", resultado);
        if (resultado != "vazio") sinais.Registrar(resultado);
        return resultado;
    }
}

public sealed class Turno(Banco banco, Transporte transporte, Sinais sinais, ILogger<Turno> log)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await using var fila = await Fila.Conectar("avisos", stoppingToken);
        var ciclo = new Ciclo(new Publicador(banco, fila), new Consumidor(banco, fila, transporte), sinais);
        while (!stoppingToken.IsCancellationRequested)
        {
            var resultado = await ciclo.Executar(stoppingToken);
            if (resultado == "vazio") await Task.Delay(250, stoppingToken);
            else log.LogInformation("Entrega {Resultado}", resultado);
        }
    }
}
```

O [BackgroundService](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/host/hosted-services?view=aspnetcore-10.0) recebe um token quando o host pede parada. Em uma interrupção durante o processamento, o fechamento do canal deixa a entrega sem confirmação disponível para outro turno. A caixa do capítulo 4 precisava tentar drenar a memória. Aqui podemos retomar a partir dos registros e da fila.

## Deixe o host cuidar da duração

Registre banco, cliente, sinais e serviço no contêiner de dependências. O host assume início e encerramento. Em caso de falha de conexão, este processo não tenta recuperar o canal sozinho. Investigue os logs e a saúde do broker antes de reiniciar. Em operação contínua, configure supervisão, reinício com recuo e alerta de indisponibilidade.

**Em `src/Central/Comandos.cs`, substitua**

```csharp
using Microsoft.Extensions.DependencyInjection;
using Fluxo;
```

**Por**

```csharp
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Fluxo;
```

**Em `src/Central/Comandos.cs`, substitua**

```csharp
        }
        var endereco = Environment.GetEnvironmentVariable("Provedor") ?? "http://localhost:5580/";
        using var servicos = new ServiceCollection().AdicionarEnvio(new Uri(endereco)).BuildServiceProvider();
        var transporte = servicos.GetRequiredService<Transporte>();
```

**Por**

```csharp
        }
        var endereco = Environment.GetEnvironmentVariable("Provedor") ?? "http://localhost:5580/";
        if (args is ["turno"])
        {
            var builder = Host.CreateApplicationBuilder();
            builder.Services.AddSingleton(banco);
            builder.Services.AdicionarEnvio(new Uri(endereco));
            builder.Services.AddSingleton<Sinais>();
            builder.Services.AddHostedService<Turno>();
            await builder.Build().RunAsync(ct);
            return 0;
        }
        using var servicos = new ServiceCollection().AdicionarEnvio(new Uri(endereco)).BuildServiceProvider();
        var transporte = servicos.GetRequiredService<Transporte>();
```

Use ouvintes locais para inspecionar as [métricas do .NET](https://learn.microsoft.com/en-us/dotnet/core/diagnostics/metrics-instrumentation) e a atividade concluída. Um turno com uma entrega e uma consulta vazia deve produzir duas atividades e um único incremento de `avisos.entregas`, marcado com `resultado=enviado`. O auxiliar `Escutar` usa o medidor desta instância. Retire em uma cópia apenas a condição `if (resultado != "vazio")` e rode `./m only SinaisTests`. O teste de atividade deve encontrar dois pontos em vez de um. Restaure a condição e confira a recuperação. A instrumentação está pronta para coleta. Ainda não configuramos exportador nem painel.

**Arquivo `tests/Checks/SinaisTests.cs`**

```csharp
using System.Diagnostics;
using System.Diagnostics.Metrics;
using Fluxo;
using Xunit;

public class SinaisTests
{
    private static MeterListener Escutar(Sinais sinais, List<(long, string)> pontos)
    {
        var ouvinte = new MeterListener();
        ouvinte.InstrumentPublished = (instrumento, receptor) =>
        {
            if (instrumento.Meter == sinais.Medidor && instrumento.Name == "avisos.entregas")
                receptor.EnableMeasurementEvents(instrumento);
        };
        ouvinte.SetMeasurementEventCallback<long>((_, valor, tags, _) =>
        {
            foreach (var tag in tags)
                pontos.Add((valor, $"{tag.Key}={tag.Value}"));
        });
        ouvinte.Start();
        return ouvinte;
    }

    [Theory]
    [InlineData("enviado")]
    [InlineData("incerto")]
    [InlineData("separado")]
    public void MedePorResultado(string resultado)
    {
        using var sinais = new Sinais();
        var pontos = new List<(long, string)>();
        using var ouvinte = Escutar(sinais, pontos);
        sinais.Registrar(resultado);
        Assert.Equal((1L, $"resultado={resultado}"), Assert.Single(pontos));
    }

    [Fact]
    public async Task EncerraAtividadeComResultado()
    {
        var ct = TestContext.Current.CancellationToken;
        using var lab = new Laboratorio();
        using var parceiro = new Parceiro();
        await using var mq = await Corretor.Criar(ct);
        using var sinais = new Sinais();
        var pontos = new List<(long, string)>();
        using var medicao = Escutar(sinais, pontos);
        var estados = new List<string>();
        using var ouvinte = new ActivityListener
        {
            ShouldListenTo = fonte => fonte == sinais.Fonte,
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllData,
            ActivityStopped = a => estados.Add(a.GetTagItem("resultado")?.ToString() ?? "-")
        };
        ActivitySource.AddActivityListener(ouvinte);
        var ciclo = new Ciclo(new Publicador(lab.Banco, mq.Fila),
            new Consumidor(lab.Banco, mq.Fila, parceiro.Transporte), sinais);
        lab.Banco.Registrar(lab.Novo());
        await ciclo.Executar(ct);
        await ciclo.Executar(ct);
        Assert.Equal(new[] { "enviado", "vazio" }, estados);
        Assert.Equal((1L, "resultado=enviado"), Assert.Single(pontos));
    }
}
```

## Observe em três terminais

Mantenha o provedor em A. Em B, rode o comando completo. Deixe-o aguardando. Em C, use o mesmo nome de projeto e porta da primeira sessão.

```bash
# Máquina B
./m only SinaisTests
./m test
docker compose exec dev dotnet run --project src/Central -- turno
```

```bash
# Máquina C
id=10000000-0000-0000-0000-000000000003
./m central novo "$id" com "Horário alterado"
./m central estado "$id"
```

Espere 65 testes e procure `Entrega enviado` em B. Se C ainda indica `ausente`, espere o log e consulte `estado` de novo. A consulta lê a entrada do consumidor. Uma saída pendente ainda pode estar aguardando publicação. O resultado final é `concluido`.

Encerre o turno com Ctrl+C antes de criar seu atalho. Mantemos um consumidor ativo por bancada. Se o terminal não transmitir a interrupção, `./m down` encerra a bancada inteira e preserva seus volumes. Nesse caso, antes de testar o atalho, rode `./m up` e depois `./m provedor` em A com o mesmo projeto e porta. Espere o servidor anunciar a escuta. O histórico em memória do provedor recomeça vazio. Em B, rode o atalho abaixo sem cadastrar o mesmo pedido outra vez.

**Em `m`, substitua**

```bash
    central) dev dotnet run --project src/Central -- "$@" ;;
    provedor) fixed "$@"; dev dotnet watch --project src/Provedor run --no-launch-profile -- --urls http://0.0.0.0:5580 ;;
    help|-h|--help)
        cat <<'HELP'
```

**Por**

```bash
    central) dev dotnet run --project src/Central -- "$@" ;;
    provedor) fixed "$@"; dev dotnet watch --project src/Provedor run --no-launch-profile -- --urls http://0.0.0.0:5580 ;;
    turno) fixed "$@"; dev dotnet run --project src/Central -- turno ;;
    help|-h|--help)
        cat <<'HELP'
```

**Em `m`, substitua**

```bash
  central [argumentos]  Rodar a central de avisos
  provedor              Acompanhar o servidor HTTP na porta interna 5580
HELP
        ;;
```

**Por**

```bash
  central [argumentos]  Rodar a central de avisos
  provedor              Acompanhar o servidor HTTP na porta interna 5580
  turno                 Processar até receber o sinal de parada
HELP
        ;;
```

```bash
# Máquina B
./m turno
```

Depois de verificar o início, encerre B e A com Ctrl+C. Em uma fila com alto volume, considere assinaturas assíncronas e *prefetch* limitado em lugar de consultas sucessivas. Separe os processos se a publicação precisar continuar durante a lentidão do fornecedor.

**Desafio.** Colocar o ID na dimensão do contador facilitaria a investigação individual. Qual seria o custo?

**Resposta comentada.** Cada novo ID abriria outra série. Use categorias limitadas para o contador e rastreamento com acesso controlado para investigar operações. Uma alta de `incerto` exige conciliação. Uma alta de `separado` pede análise da fila de erros. Nenhum desses contadores mede diretamente os efeitos no fornecedor.

**A seguir** · [13. Cinco quedas no turno de Nina](13%20-%20Cinco%20quedas%20no%20turno%20de%20Nina.md)
