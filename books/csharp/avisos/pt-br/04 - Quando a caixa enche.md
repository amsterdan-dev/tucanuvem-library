# 4. Quando a caixa enche

Dez atendentes finalizam consultas enquanto o provedor leva um segundo por chamada. A recepção quer continuar trabalhando. Podemos colocar os avisos em uma fila dentro do processo. Antes de escolher o tamanho, responda a uma pergunta mais importante. **O que o atendente verá quando faltar espaço?**

## Faça a pressão voltar a quem produz

Um [Channel](https://learn.microsoft.com/en-us/dotnet/core/extensions/channels) separa quem escreve de quem lê. Criaremos um canal limitado com um leitor e vários escritores possíveis. No modo `Wait`, `TryWrite` devolve `false` se a caixa estiver cheia. Uma caixa já fechada também devolve `false`. Esse resultado informa que o aviso não entrou. Sozinho, não revela o motivo. Durante uma parada, o atendimento precisa de outro sinal para saber que deve encerrar a admissão. Com a caixa aberta, `WriteAsync` permite aguardar uma vaga, respeitando o token de cancelamento. Uma aplicação pode recusar a entrada imediatamente ou aguardar dentro do prazo do cliente. Precisa comunicar a escolha.

```text
Atendente A ─┐
             ├──> [ vaga 1 | vaga 2 ] ──> plantão ──> HTTP
Atendente B ─┘
```

No desenho, o plantão retira um aviso antes de começar a chamada. Dois lugares ocupados podem coexistir com uma terceira operação em andamento. A capacidade limita o que aguarda na caixa. Se milhares de produtores ficarem esperando fora dela, ainda haverá pressão de memória.

**Arquivo `src/Fluxo/Caixa.cs`**

```csharp
using System.Threading.Channels;
using Microsoft.Extensions.Hosting;

namespace Fluxo;

public sealed class Caixa(int capacidade)
{
    private readonly Channel<Aviso> fila = Channel.CreateBounded<Aviso>(new BoundedChannelOptions(capacidade)
    {
        FullMode = BoundedChannelFullMode.Wait,
        SingleReader = true
    });

    public bool Tentar(Aviso aviso) => fila.Writer.TryWrite(aviso);
    public ValueTask Esperar(Aviso aviso, CancellationToken ct) => fila.Writer.WriteAsync(aviso, ct);
    public IAsyncEnumerable<Aviso> Ler(CancellationToken ct) => fila.Reader.ReadAllAsync(ct);
    public void Fechar() => fila.Writer.TryComplete();
}

public sealed class Plantao(Caixa caixa, Func<Aviso, CancellationToken, Task> enviar) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var aviso in caixa.Ler(stoppingToken))
            await enviar(aviso, stoppingToken);
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        caixa.Fechar();
        try
        {
            if (ExecuteTask is not null) await ExecuteTask.WaitAsync(cancellationToken);
        }
        finally { await base.StopAsync(cancellationToken); }
    }
}
```

`Plantao` recebe uma função assíncrona. Isso nos permite observar a ordem de leitura sem rede e depois conectar o transporte verdadeiro. `ExecuteAsync` aguarda um envio por vez. Em uma parada solicitada, primeiro fechamos a escrita. A leitura continua até esvaziar. Só aguardamos dentro do orçamento de encerramento recebido por `StopAsync`. O `finally` pede também a parada da classe base.

## Pare com trabalho por fazer

Em `RecusaExcessoSemDescartarPrimeiro`, guarde o primeiro aviso e leia a caixa depois de fechar a escrita. Só ele pode sair. Assim você também detecta uma implementação que recuse o segundo e perca o primeiro.

Um erro comum é cancelar o leitor antes de fechar a caixa. Para detectá-lo, o teste começa com dois avisos já aceitos e pede a parada logo após iniciar. Outro teste preenche uma única vaga, guarda a tarefa de escrita seguinte e cancela essa espera.

**Arquivo `tests/Checks/CaixaTests.cs`**

```csharp
using Fluxo;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using System.Net.Http.Json;
using Xunit;

public class CaixaTests
{
    private static Aviso Novo() => new(Guid.NewGuid(), "Chegou", true);

    [Fact]
    public async Task RecusaExcessoSemDescartarPrimeiro()
    {
        var caixa = new Caixa(1);
        var primeiro = Novo();
        Assert.True(caixa.Tentar(primeiro));
        Assert.False(caixa.Tentar(Novo()));
        caixa.Fechar();
        var lidos = new List<Aviso>();
        await foreach (var a in caixa.Ler(TestContext.Current.CancellationToken))
            lidos.Add(a);
        Assert.Equal(primeiro, Assert.Single(lidos));
    }

    [Fact]
    public async Task EsperaPodeSerCancelada()
    {
        var caixa = new Caixa(1);
        caixa.Tentar(Novo());
        using var limite = new CancellationTokenSource();
        var espera = caixa.Esperar(Novo(), limite.Token).AsTask();
        Assert.False(espera.IsCompleted);
        limite.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => espera);
    }

    [Fact]
    public async Task DrenaNaOrdemAntesDeParar()
    {
        var caixa = new Caixa(2);
        var lote = new[] { Novo(), Novo() };
        var lidos = new List<Aviso>();
        foreach (var aviso in lote) caixa.Tentar(aviso);
        using var plantao = new Plantao(caixa, (a, _) =>
        {
            lidos.Add(a);
            return Task.CompletedTask;
        });
        var ct = TestContext.Current.CancellationToken;
        await plantao.StartAsync(ct);
        await plantao.StopAsync(ct);
        Assert.Equal(lote, lidos);
        Assert.False(caixa.Tentar(Novo()));
    }

    [Fact]
    public async Task EntregaForaDaChamada()
    {
        using var host = new WebApplicationFactory<Program>();
        using var provedor = RedeDeTeste.Ligar(host);
        var caixa = new Caixa(1);
        var a = Novo();
        using var plantao = new Plantao(caixa, provedor.GetRequiredService<Transporte>().Enviar);
        var ct = TestContext.Current.CancellationToken;
        caixa.Tentar(a);
        await plantao.StartAsync(ct);
        await plantao.StopAsync(ct);
        using var http = host.CreateClient();
        var h = await http.GetFromJsonAsync<Historico>($"/historico/{a.Id}", ct);
        Assert.Equal(1, h!.Efeitos);
    }
}
```

```bash
# Máquina
./m only CaixaTests
./m test
```

Espere quatro casos novos e 20 ao todo. A sequência lida deve coincidir com a sequência oferecida. Se uma escrita fica travada, procure uma espera por espaço que ocorre antes de iniciar o único leitor. A aplicação precisa de alguém que possa liberar a vaga.

**Desafio.** Troque `Wait` por `DropOldest`. Rode os testes da caixa e restaure o valor inicial. Qual promessa feita à recepção mudou?

**Resposta comentada.** A segunda escrita pode ter sucesso descartando a primeira. Isso pode servir para uma tela interessada apenas na posição mais recente de um veículo. Aqui cada aviso tem um destinatário à espera. Mesmo mantendo `Wait`, uma exceção no envio ou uma queda abrupta ainda ameaça o trabalho aceito. Vamos medir essa perda.

**A seguir** · [5. O processo acabou e o aviso sumiu](05%20-%20O%20processo%20acabou%20e%20o%20aviso%20sumiu.md)
