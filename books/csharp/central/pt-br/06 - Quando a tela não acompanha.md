# 6. Quando a tela não acompanha

A central entrega três recados. O celular de Bia está ocupado redesenhando a tela e só consegue guardar dois por enquanto. O que deve acontecer com o terceiro?

Um colega sugere descartar o recado mais antigo. É o que faria num painel de temperatura. Outro prefere esperar, mesmo que essa escolha segure os demais clientes. Vamos medir o que cada decisão permite perceber e escolher uma saída para o atendimento.

## Separe a memória do histórico

Imagine duas bandejas. Na primeira há duas vagas para trabalho imediato. Na segunda ficam as mensagens já registradas, com suas posições. Quando falta espaço na primeira, podemos marcar que será preciso voltar à segunda. O histórico continua sendo a fonte do conteúdo.

Em `aulas/06.cs` a primeira bandeja é um [canal limitado do .NET](https://learn.microsoft.com/en-us/dotnet/core/extensions/channels). Com o modo `Wait`, uma escrita assíncrona pode esperar por espaço. `TryWrite` pergunta se é possível escrever **agora**. Se não houver vaga, recebemos `false` e tomamos uma decisão sem bloquear o produtor. Concluímos as escritas antes de iniciar a leitura para criar uma tela previsivelmente lenta.

```csharp
using System.Threading.Channels;

static partial class Central
{
    public static async Task Aula06(bool erro, string[] args)
    {
        var fila = Channel.CreateBounded<Mensagem>(new BoundedChannelOptions(2)
        {
            FullMode = erro ? BoundedChannelFullMode.DropOldest : BoundedChannelFullMode.Wait
        });
        bool buscar = false;
        foreach (var m in Historico.Where(x => x.Sala == "azul"))
            if (!fila.Writer.TryWrite(m)) buscar = true;
        fila.Writer.Complete();
        var vistas = new List<long>();
        await foreach (var item in fila.Reader.ReadAllAsync()) vistas.Add(item.Posicao);
        if (buscar)
        {
            var apos = vistas.LastOrDefault();
            vistas.AddRange(Historico.Where(m => m.Sala == "azul" && m.Posicao > apos).Select(m => m.Posicao));
        }
        Console.WriteLine($"busca={buscar} posições={string.Join(",", vistas)}");
        Exigir(buscar && vistas.SequenceEqual([1L,2L,3L]), "perda silenciosa");
    }
}
```

```bash
docker compose run --rm -T dev bash montar 06 aula
docker compose run --rm -T dev bash montar 06 erro

./m aula 06
./m erro 06
docker compose run --rm -T dev bash validar 06
```

No modo saudável a fila conserva 1 e 2 e `buscar` fica verdadeiro. Depois de ler os dois, a tela pede o que falta a partir de 2. O resultado é `1,2,3`. Com `DropOldest` a terceira escrita é aceita porque o canal abriu espaço descartando a primeira. A chamada ao produtor parece bem-sucedida. A leitora recebe 2 e 3 e não sabe que perdeu a pergunta.

## Qual parte precisa de um limite?

Em `aulas/01.cs`, acrescente uma vírgula depois da mensagem verde de `Historico`, seguida de `new("azul", 4, "Voltei.")`. Mantenha a capacidade dois e rode `./m aula 06`. A impressão já mostra `1,2,3,4`, mas a comparação fixa ainda espera três posições e o programa sai com 42. Em `aulas/06.cs`, ajuste a expectativa para `[1L,2L,3L,4L]` e rode `./m aula 06` outra vez. Espere `OK  06`. Restaure os dois arquivos e confirme `busca=True posições=1,2,3` antes de avançar. A prova correta ainda recupera o restante enquanto o histórico estiver disponível. Agora imagine cem mil clientes com duas vagas de 512 bytes cada. São cerca de 102 milhões de bytes de conteúdo, fora objetos, conexões, metadados e buffers. Limitar apenas o número de itens deixa em aberto o tamanho de cada um.

Por que `vistas.LastOrDefault()` serve aqui? Terminamos todas as tentativas de escrita antes de retirar o primeiro item. Depois da primeira recusa a fila continua cheia. Agora intercale as ações no papel. Entram 1 e 2, a fila recusa 3, a tela retira 1 e a fila aceita 4. A tela vê 1, 2 e 4. Pedir o histórico depois de 4 perderia a mensagem 3. Aplique a regra da aula 1 e peça tudo depois de 2. Na aula 10 vamos tratar também a repetição de 4.

Um fluxo contínuo não deve esperar esvaziar uma fila que talvez nunca termine. Na bancada ela é fechada para delimitar o experimento. Em um servidor, use uma fila limitada por conexão, defina um prazo para consumo e, se o atraso crescer demais, interrompa a entrega e peça retomada pelo histórico. Acompanhe clientes atrasados e posições pendentes. Um cliente lento não deveria segurar uma sala inteira.

## Um exercício em dois produtos

Um sensor manda a posição atual do caminhão e outra mensagem informa que a entrega foi recusada. Que perda aceitaria? Uma posição recente pode substituir uma amostra antiga para desenhar o mapa. A recusa muda o estado do atendimento e exige registro recuperável. Duas mensagens transportadas pelo mesmo socket podem merecer políticas diferentes. Vamos levar essa distinção para uma biblioteca que dá nomes às operações de cada lado.

---

[Duas direções no mesmo fio](05%20-%20Duas%20dire%C3%A7%C3%B5es%20no%20mesmo%20fio.md) · [Sumário](Sum%C3%A1rio.md) · [A conversa ganha métodos](07%20-%20A%20conversa%20ganha%20m%C3%A9todos.md)
