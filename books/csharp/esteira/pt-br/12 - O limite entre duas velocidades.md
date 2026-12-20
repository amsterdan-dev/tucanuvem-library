# 12. O limite entre duas velocidades

O leitor entrega duas fichas enquanto a mesa tem espaço para uma. Se ele colocar a segunda sobre a primeira ou jogá-la fora, a cooperativa perde uma decisão. Que resposta a mesa deve dar a quem está tentando entregar a segunda?

## Observe o envio antes de abrir espaço

Um canal liga uma ponta de escrita a uma ponta de leitura. Na nossa experiência, `Channel<int>` carrega os números das fichas. Comece em `aulas/12.cs` com capacidade um. Anote o resultado que espera para o segundo envio enquanto a primeira ficha ainda está dentro. É importante consultar o estado da espera antes de remover a primeira.

![Ao ocupar a única vaga, a primeira ficha obriga o segundo envio a aguardar. A retirada libera o envio.](imagens/fila.png)

O modo `Wait` faz a demora do destino repercutir em quem produz. Quando falta espaço, a operação de escrita permanece pendente. Chamamos esse mecanismo de contrapressão. Para funcionar, o produtor precisa aguardar de fato, sem continuar fabricando fichas e acumulando tarefas de escrita por fora.

```csharp
static partial class Esteira
{
    static Channel<T> Fila<T>(int capacidade, bool descartar = false) =>
        Channel.CreateBounded<T>(new BoundedChannelOptions(capacidade)
        {
            SingleReader = true, SingleWriter = true,
            FullMode = descartar ? BoundedChannelFullMode.DropWrite : BoundedChannelFullMode.Wait
        });

    static async Task ConferirDescarte(BoundedChannelFullMode modo, int perdido, int[] ordem)
    {
        var perdas = new List<int>();
        var canal = Channel.CreateBounded<int>(new BoundedChannelOptions(2)
        {
            FullMode = modo, SingleReader = true, SingleWriter = true
        }, perdas.Add);
        for (int i = 1; i <= 3; i++)
            Exigir(canal.Writer.TryWrite(i), "escrita recusada");
        canal.Writer.Complete();
        var lidas = new List<int>();
        await foreach (var n in canal.Reader.ReadAllAsync()) lidas.Add(n);
        Console.WriteLine($"{modo} perda={string.Join(',', perdas)} fila={string.Join(',', lidas)}");
        Exigir(perdas.SequenceEqual([perdido]) && lidas.SequenceEqual(ordem), "política de descarte");
    }

    public static async Task Aula12(bool erro, string[] args)
    {
        await ConferirDescarte(BoundedChannelFullMode.DropWrite, 3, [1, 2]);
        await ConferirDescarte(BoundedChannelFullMode.DropOldest, 1, [2, 3]);
        await ConferirDescarte(BoundedChannelFullMode.DropNewest, 2, [1, 3]);
        var fila = Fila<int>(1, erro);
        await fila.Writer.WriteAsync(1);
        var envio = fila.Writer.WriteAsync(2);
        bool esperou = !envio.IsCompleted;
        int primeira = await fila.Reader.ReadAsync();
        await envio;
        fila.Writer.Complete();
        var vistas = new List<int> { primeira };
        await foreach (int n in fila.Reader.ReadAllAsync()) vistas.Add(n);
        Console.WriteLine($"esperou={esperou} recebidas={string.Join(',', vistas)}");
        Exigir(esperou && vistas.SequenceEqual([1, 2]), "envio descartado");
    }
}
```

## Quatro escolhas quando o canal enche

| Política | Quem pode desaparecer |
| --- | --- |
| Wait | Ninguém por falta de espaço. O envio pode ser cancelado |
| DropWrite | O item que está chegando |
| DropOldest | O mais antigo que ainda está na fila |
| DropNewest | O mais recente entre os que já estavam na fila |

A [biblioteca de canais](https://learn.microsoft.com/en-us/dotnet/core/extensions/channels) permite descrever essas escolhas ao construir a fila. `SingleReader` e `SingleWriter` informam como usaremos cada ponta para que a biblioteca possa otimizar o caminho. São compromissos dos chamadores. Se mudar a quantidade de consumidores, reveja essa configuração.

```bash
docker compose run --rm -T dev bash montar 12 aula
docker compose run --rm -T dev bash montar 12 erro

./m aula 12
./m erro 12
docker compose run --rm -T dev bash validar 12
```

Com o descarte, a espera termina e a saída mostra `esperou=False recebidas=1`. A operação respeitou a política solicitada, que era inadequada para os preços. Com a espera, o primeiro `ReadAsync` abre espaço, o envio termina e o consumidor observa 1 e 2. `Complete` comunica que acabaram as escritas. A leitura ainda pode retirar a segunda ficha que já estava dentro. Fechar a escrita é diferente de apagar o conteúdo.

## A escrita deu certo e uma oferta sumiu

Na primeira fila só havia uma ficha. A mais antiga e a mais recente eram a mesma. Para separar essas políticas, cubra as três chamadas de `ConferirDescarte` e desenhe duas vagas ocupadas por 1 e 2. Se chegar 3, quem sai com `DropNewest`? Qual será a ordem de leitura?

A [sobrecarga de `CreateBounded` com `itemDropped`](https://learn.microsoft.com/dotnet/api/system.threading.channels.channel.createbounded?view=net-10.0) permite observar a perda. Passamos `perdas.Add` como a função a chamar para cada descarte. Neste ensaio só um produtor escreve e a contagem cabe em memória. Num serviço com vários produtores, um contador com `Interlocked.Increment` evita guardar uma lista crescente e compartilhar escritas em `List`.

Repita `./m aula 12`. As três políticas aceitam as três operações de escrita. Com `DropNewest`, a ficha 2 sai para dar lugar à 3. Procure `DropNewest perda=2 fila=1,3`. Com `DropWrite`, some a própria 3. Com `DropOldest`, sai a 1. A contagem final de duas fichas serve para as três explicações. Só a identidade de cada ficha e a ordem distinguem os casos.

Troque somente o argumento `DropNewest` por `DropOldest`, preservando a previsão. Espere `FALHA 12 política de descarte` e saída 42. Restaure a chamada antes de avançar. A fila usada na importação mantém `Wait`, porque precisamos de uma decisão para cada preço.

## Quantos bytes compramos com uma vaga

Se trocarmos o inteiro por um lote, a unidade do limite será o lote. Com duas vagas ainda pode haver um lote entregue ao consumidor e outro pronto na mão do produtor. Multiplique a quantidade de lotes simultâneos pelo maior tamanho permitido e some as cópias transitórias. Esse cálculo deixa de funcionar se a origem puder criar lotes de tamanho arbitrário.

**Escolha para um sensor.** Um painel mostra a temperatura atual e um relatório procura o maior pico do dia. Podem compartilhar um canal de capacidade um que preserva apenas o valor mais recente?

**Resposta.** Atualizar a tela com a medição mais recente pode ser suficiente. Perder um pico antes de registrá-lo invalida o relatório. Calcule ou registre o máximo antes de descartar amostras destinadas só à tela. Falta resolver outro impasse. Se a mesa quebrar, quem vai retirar a primeira ficha para liberar a segunda?

---

[Quem devolve a vaga](11%20-%20Quem%20devolve%20a%20vaga.md) · [Sumário](Sum%C3%A1rio.md) · [A outra ponta da fila](13%20-%20A%20outra%20ponta%20da%20fila.md)
