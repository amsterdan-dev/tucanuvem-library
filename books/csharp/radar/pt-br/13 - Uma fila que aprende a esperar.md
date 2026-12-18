# 13. Uma fila que aprende a esperar

Às 8h a escola enviou três pedidos, numerados 1, 2 e 3. A equipe respondeu “fila encerrada sem erros”. No recibo da expedição aparecem apenas 1 e 2. Onde procurar o terceiro?

Vamos retirar rede, banco e paralelismo da história. Há um único produtor e um único leitor. Até esse sistema pode perder um pedido. A pergunta que decide o caso é precisa. **Quando o produtor passa a ter o direito de dizer que o pedido entrou?**

## Trace a fronteira

Desenhe uma caixa com dois espaços. À esquerda escreva “produtor” e à direita “leitor”. Use o dedo para acompanhar o terceiro pedido nesta tabela.

| Instante | Dentro da caixa | Fora da caixa |
| --- | --- | --- |
| Duas escritas concluídas | 1, 2 | 3 ainda com o produtor |
| Tentativa imediata recusada | 1, 2 | 3 ainda com o produtor |
| Escrita assíncrona pendente | 1, 2 | 3 aguardando admissão |
| Leitura de 1 e escrita concluída | 2, 3 | 1 com o leitor |
| Escrita fechada | 2, 3 | faltam duas leituras |

O `SemaphoreSlim` do capítulo 9 limita quantos entram em uma região. Ele não carrega os pedidos. Um `Channel<int>` transporta os identificadores e liga os ritmos de quem produz e de quem lê. A capacidade finita torna o acúmulo visível. Quando o consumidor desacelera, o produtor também pode precisar parar. Essa propagação da pressão no sentido oposto ao fluxo dos itens é o *backpressure*.

No modo `Wait`, `TryWrite` responde imediatamente. Aqui sabemos que o canal está aberto, cheio e sem outro escritor. Portanto `false` significa que o item ainda é nosso. Em outro contexto, o escritor já poderia estar fechado. `WriteAsync` permite aguardar uma vaga. Tentar de novo só é correto porque a primeira tentativa recusou o item. Repetir uma escrita aceita duplicaria o pedido.

**Arquivo `Radar/Fila.cs`**

```csharp
using System.Threading.Channels;

static class Fila
{
    public static async Task<int> Drenar(bool perder)
    {
        var canal = Channel.CreateBounded<int>(new BoundedChannelOptions(2)
        {
            FullMode = BoundedChannelFullMode.Wait,
            SingleWriter = true,
            SingleReader = true
        });
        var entrada = canal.Writer;
        var saida = canal.Reader;
        using var prazo = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        var ct = prazo.Token;
        await entrada.WriteAsync(1, ct);
        await entrada.WriteAsync(2, ct);

        bool imediato = entrada.TryWrite(3);
        if (imediato) return 31;
        Task? pendente = perder ? null : entrada.WriteAsync(3, ct).AsTask();
        bool espera = pendente is { IsCompleted: false };
        Console.WriteLine($"imediato={imediato} espera={espera}");

        var lidos = new List<int> { await saida.ReadAsync(ct) };
        if (pendente != null) await pendente;
        if (!entrada.TryComplete()) return 31;
        bool terminouCedo = saida.Completion.IsCompleted;
        await foreach (int id in saida.ReadAllAsync(ct))
            lidos.Add(id);
        await saida.Completion.WaitAsync(ct);
        Console.WriteLine($"drenados={string.Join(",", lidos)} fim={saida.Completion.IsCompletedSuccessfully}");
        if (terminouCedo || espera == perder) return 31;
        if (lidos.SequenceEqual([1, 2, 3])) return 0;
        return lidos.SequenceEqual([1, 2]) ? 30 : 31;
    }
}
```

`SingleReader` e `SingleWriter` são compromissos de quem usa o canal. Se mudar o número de produtores simultâneos, reveja as opções. Elas permitem otimizações internas. Não constituem uma barreira que expulsa o segundo produtor.

Repare na posição de `await pendente`. Uma escrita devolve um `ValueTask`. Convertê-lo uma vez em `Task` facilita observar e depois aguardar a mesma operação. Neste roteiro a mesma sequência de instruções conduz os dois papéis. Se ela esperar pela vaga antes de ler o 1, quem vai abrir a vaga? Cinco segundos depois, o cancelamento encerrará esse teste com erro. O prazo protege o laboratório de uma espera sem fim.

**Em `Radar/Program.cs`, substitua**

```csharp
Console.Error.WriteLine("Uso: ambiente [esperado] | pacotes n | fila | pausa pronta|pendente | encontro fila|juntas | paralelo n grau | falhas primeira|todas | cancelar local|usuario|prazo | limite reter|liberar | vaga ler|trocar | caixas ciclo|ordem | pool bloquear|aguardar");
```

**Por**

```csharp
if (args is ["canal", "perder" or "esperar"])
    return await Fila.Drenar(args[1] == "perder");

Console.Error.WriteLine("Uso: ambiente [esperado] | pacotes n | fila | pausa pronta|pendente | encontro fila|juntas | paralelo n grau | falhas primeira|todas | cancelar local|usuario|prazo | limite reter|liberar | vaga ler|trocar | caixas ciclo|ordem | pool bloquear|aguardar | canal perder|esperar");
```

## O fim que engana

```bash
# Máquina A
docker compose run --rm -T dev dotnet run --project Radar -c Release -- canal perder
echo "$?"
docker compose run --rm -T dev dotnet run --project Radar -c Release -- canal esperar
echo "$?"
```

```text
imediato=False espera=False
drenados=1,2 fim=True
30
imediato=False espera=True
drenados=1,2,3 fim=True
0
```

Compare as duas últimas palavras de cada execução. Ambas terminaram com sucesso do ponto de vista do leitor do canal. A primeira falhou do ponto de vista da escola. O canal só prometeu entregar os itens aceitos. Se a única métrica fosse “o leitor encerrou sem erro”, perderíamos o pedido em silêncio.

Na versão corrigida, liberar um espaço permite que a terceira escrita conclua. Somente depois fechamos a entrada com `TryComplete`. O leitor ainda tem itens. `Completion` deve ficar incompleta até que sejam retirados. `ReadAllAsync` atravessa o que restou e encerra a enumeração. O código 31 identifica uma premissa quebrada no roteiro. O 30 identifica a perda específica. Conferir os números em ordem também detectaria uma duplicação que mantivesse a contagem igual a três.

O atalho deixa curto o caminho para comparar os dois contratos de admissão.

**Em `m`, substitua**

```bash
  help) echo "ambiente | pacotes | fila | pausa | encontro | paralelo | falhas | cancelar | limite | vaga | caixas | pool | dotnet | shell | down" ;;
```

**Por**

```bash
  help) echo "ambiente | pacotes | fila | pausa | encontro | paralelo | falhas | cancelar | limite | vaga | caixas | pool | canal | dotnet | shell | down" ;;
  canal) radar canal "$@" ;;
```

```bash
# Máquina A
./m canal perder
echo "$?"
./m canal esperar
echo "$?"
```

## O custo que saiu da caixa

Suponha que cada pedido ocupe 1 MiB. A caixa tem dois lugares, mas mil chamadas a `WriteAsync` foram iniciadas sem esperar pelas anteriores. As operações pendentes ainda precisam guardar seus itens. A fila visível continua pequena enquanto o processo retém quase um gigabyte a mais. É por isso que um produtor que lê um arquivo grande deve aguardar a escrita antes de buscar o próximo item. Para vários produtores, defina também quantos podem ingressar.

Aceitar o item em memória também não equivale a concluir o envio. Um consumidor pode retirá-lo e falhar antes da entrega. Uma queda do processo pode apagar tudo. Se a promessa ao cliente precisa sobreviver a reinícios, registre a intenção de forma durável, identifique o pedido e trate a repetição na entrega. O projeto Avisos investiga essa fronteira.

A [introdução a Channels de Stephen Toub](https://devblogs.microsoft.com/dotnet/an-introduction-to-system-threading-channels/) acompanha a implementação desde uma fila simples. Veja as [políticas de capacidade](https://learn.microsoft.com/en-us/dotnet/core/extensions/channels) antes de escolher o que fazer ao lotar.

## Sua vez

Em uma cópia, mova `if (pendente != null) await pendente;` para imediatamente antes de criar `lidos`. Rode `./m canal esperar`. Preveja qual lado precisa fazer progresso e qual evento interrompe a espera. Restaure a linha, repita e confirme os três identificadores.

Agora troque no papel os pedidos por amostras de temperatura que chegam a cada segundo. Um painel só precisa do dado mais recente. Já um serviço de auditoria precisa de todos. Que decisão tomaria para cada consumidor?

### Depois da tentativa

A escrita aguarda espaço e o único leitor ainda não começou. O cancelamento quebra a espera e o comando termina com erro. Restaurar a ordem devolve o código zero. Para o painel, descartar a amostra mais antiga pode ser aceitável com um contador de perdas e o horário da última leitura. Para auditoria, adie a leitura da fonte, use persistência e confirme o processamento. Nos modos de descarte, uma escrita pode até sinalizar sucesso enquanto algum item é descartado. Por isso mudamos a política junto com a promessa que fazemos a quem envia.

[Voltar ao sumário](Sum%C3%A1rio.md)
