# 2. O segundo que custou pouco

A primeira escola quer um pacote com um livro de cada prateleira por até R$ 59,00. A equipe quer saber quantas combinações pode oferecer. Davi encontrou duas pausas no painel, ambas da ordem de décimos de segundo. Para ele basta colocar mais processadores. Para Lia, o sistema deve estar esperando a internet.

Vamos produzir duas demoras sem sair da máquina. Qual delas você tentaria reduzir repartindo o trabalho? E como detectaria que uma versão ficou rápida porque deixou de considerar parte dos pacotes?

## Uma conta pequena antes de um laço grande

Cada prateleira representa uma categoria. As três têm a mesma sequência de preços, mas as posições identificam títulos diferentes. O livro A0 vem da primeira, B0 da segunda, C0 da terceira. Trocar A0 por A1 produz outro pacote, mesmo se o total coincidir com o de outra escolha.

Comece com dois títulos por prateleira. O primeiro de cada uma custa 1.500 centavos. O segundo custa 2.200. Escreva as oito trincas de índices em uma folha. Marque quais cabem **inclusive** no limite de 5.900.

| Quantos dos mais caros | Trincas | Preço unitário do pacote | Dentro do teto |
| --- | --- | --- | --- |
| Nenhum | 000 | 4500 | 1 |
| Um | 100, 010, 001 | 5200 | 3 |
| Dois | 110, 101, 011 | 5900 | 3 |
| Três | 111 | 6600 | 0 |

O conjunto de controle tem oito visitas, sete pacotes aceitos e soma de preços de 37.800 centavos entre os aceitos. A escola comprará só um. A soma serve como verificação adicional. Se alguém substituir três pacotes de 5.900 por três de 5.200, o número de aceitos será o mesmo e a soma denunciará a troca. Duas coleções diferentes ainda podem compartilhar contagem e soma. Para provar a identidade de cada pacote precisaríamos conferir as trincas.

Com `n` opções em cada categoria, cada escolha da primeira combina com `n` da segunda e cada par combina com `n` da terceira. São `n³` visitas. Dobrar as opções multiplica o trabalho de enumeração por oito. Antes de comprar oito vezes a capacidade, vale perguntar se precisamos enumerar tudo.

## Dois relógios com unidades iguais

O [Stopwatch](https://learn.microsoft.com/en-us/dotnet/api/system.diagnostics.stopwatch?view=net-10.0) acompanha o tempo decorrido. É o que interessa a quem está na fila. O [TotalProcessorTime](https://learn.microsoft.com/en-us/dotnet/api/system.diagnostics.process.totalprocessortime?view=net-10.0) acumula o tempo de CPU gasto pelo processo, incluindo execução de sistema atribuída a ele. Lemos o segundo antes e depois e calculamos a diferença. O trabalho de outras threads do mesmo processo, inclusive do runtime, também pode entrar na conta.

Retome a pasta do capítulo 1. Mantenha o observador desligado durante as medições.

**Arquivo `Radar/Relogio.cs`**

```csharp
using System.Diagnostics;

static class Relogio
{
    public static T Medir<T>(string nome, Func<T> acao)
    {
        using var processo = Process.GetCurrentProcess();
        var antes = processo.TotalProcessorTime;
        var inicio = Stopwatch.GetTimestamp();
        T valor = acao();
        var parede = Stopwatch.GetElapsedTime(inicio);
        var cpu = processo.TotalProcessorTime - antes;
        Console.WriteLine($"{nome} parede={parede.TotalMilliseconds:F1} ms " +
            $"cpu={cpu.TotalMilliseconds:F1} ms");
        return valor;
    }
}
```

`Func<T>` recebe uma operação sem parâmetros e com resultado do tipo `T`. A chamada `acao()` acontece entre duas leituras do relógio. Um resultado calculado antes da chamada a `Medir` ficaria fora da janela. Imprimimos depois para não medir a impressão do próprio relatório.

Cada leitura leva algum tempo. As janelas são próximas, mas suas bordas diferem. Para um laço muito curto, a resolução e o arredondamento podem esconder o trabalho. Para várias threads, a soma pode inclusive superar o tempo decorrido. Subtrair CPU de parede não calcula com precisão o tempo de rede.

## Calcule sem guardar milhões de trincas

**Arquivo `Radar/Pacotes.cs`**

```csharp
readonly record struct Resumo(long Testados, long Cabem, long Soma);

static class Pacotes
{
    static int Preco(int i) => 1500 + i * 700 % 2001;

    public static Resumo Contar(int n, int inicio, int fim)
    {
        long testados = 0, cabem = 0, soma = 0;
        for (int a = inicio; a < fim; a++)
        for (int b = 0; b < n; b++)
        {
            int parcial = Preco(a) + Preco(b);
            for (int c = 0; c < n; c++)
            {
                int preco = parcial + Preco(c);
                testados++;
                if (preco <= 5900)
                {
                    cabem++;
                    soma += preco;
                }
            }
        }
        return new(testados, cabem, soma);
    }

    public static int Conferir(int n)
    {
        var pequeno = Contar(2, 0, 2);
        if (pequeno != new Resumo(8, 7, 37800))
        {
            Console.Error.WriteLine($"Falha na amostra: {pequeno}");
            return 11;
        }

        _ = Contar(64, 0, 64);
        Relogio.Medir("pausa", () => { Thread.Sleep(250); return 0; });
        var lote = Relogio.Medir("calculo", () => Contar(n, 0, n));
        Console.WriteLine(lote);
        return lote.Testados == (long)n * n * n ? 0 : 12;
    }
}
```

A fórmula de teste produz preços reproduzíveis. O resto da divisão por 2001 mantém a parcela adicional entre 0 e 2000. Os dois primeiros valores dão exatamente o exemplo anterior. O gerador evita guardar três catálogos grandes e remove a rede da medição. Os preços estão em centavos inteiros. Para a soma, usamos `long` porque o total de muitas compras ultrapassa o limite de `int`.

Observe o laço externo. `inicio` pertence ao intervalo, `fim` fica de fora. Para medir tudo chamamos `Contar(n, 0, n)`. Para dividir, poderemos usar `[0, k)` e `[k, n)`. A primeira fatia termina antes de k. A próxima começa em k. Nenhum pacote com primeira escolha k desaparece ou se repete.

`Resumo` é um valor imutável cujos campos participam da igualdade gerada pelo compilador. O exemplo resolvido à mão vira uma condição executável. A chamada com 64 aquece o caminho antes da medição maior. Isso reduz parte do custo de estreia, sem impedir recompilação pelo runtime.

`Thread.Sleep` bloqueia por um intervalo a thread que o chama. Usamos esse bloqueio como controle. Durante a pausa, a thread não serve a outro pedido. Em uma API que precisa esperar por HTTP haverá uma opção melhor. Voltaremos a isso no capítulo 4.

**Em `Radar/Program.cs`, substitua**

```csharp
Console.Error.WriteLine("Uso: ambiente [esperado]");
```

**Por**

```csharp
if (args is ["pacotes", var tamanho] && int.TryParse(tamanho, out int n) && n is >= 2 and <= 640)
    return Pacotes.Conferir(n);

Console.Error.WriteLine("Uso: ambiente [esperado] | pacotes n");
```

O intervalo de 2 a 640 limita a carga deste laboratório. A conversão para `long` antes da multiplicação em `Conferir` também deixa explícito em qual tipo queremos calcular a expressão.

```bash
# Máquina A
docker compose run --rm -T dev dotnet run --project Radar -c Release -- pacotes 2
docker compose run --rm -T dev dotnet run --project Radar -c Release -- pacotes 480
echo "$?"
```

O primeiro comando verifica a conta que cabe no papel. O segundo executa 480 × 480 × 480 visitas no mesmo laço. Exija saída zero e procure estes dois resultados, respectivamente.

```text
Resumo { Testados = 8, Cabem = 7, Soma = 37800 }
Resumo { Testados = 110592000, Cabem = 6312574, Soma = 35031924984 }
```

Saída 11 marca a divergência na amostra, 12 a divergência no total de visitas e 2 uma combinação de argumentos inválida. Se o build parar, ainda não chegamos à regra de preço.

**Em `m`, substitua**

```bash
  help) echo "ambiente | dotnet | shell | down" ;;
```

**Por**

```bash
  help) echo "ambiente | pacotes | dotnet | shell | down" ;;
  pacotes) radar pacotes "$@" ;;
```

```bash
# Máquina A
./m pacotes 480
./m pacotes 2
./m pacotes 0
echo "$?"
```

O último comando deve devolver 2. No laboratório de referência, com a mesma carga de 480, compilação Release, Intel Core i5-1235U e cota de duas CPUs, anotamos os pares abaixo. Cada linha veio de um processo. A medição exclui a inicialização do Docker e a compilação do projeto.

| Execução | Pausa, parede | Pausa, CPU | Cálculo, parede | Cálculo, CPU |
| --- | --- | --- | --- | --- |
| 1 | 250,3 ms | 0,6 ms | 134,3 ms | 133,4 ms |
| 2 | 250,4 ms | 1,0 ms | 117,5 ms | 117,3 ms |

Um cálculo levou menos tempo de calendário e consumiu muito mais CPU. A relação `133,4 / 134,3` sugere ocupação média próxima de um processador durante aquele trecho. O programa estava majoritariamente calculando. A pausa ocupou a thread, embora tenha custado pouca CPU. Dois pontos mostram variação. São insuficientes para estabelecer uma meta de latência.

## O pacote que sumiu na fronteira

Em uma cópia, troque apenas `preco <= 5900` por `preco < 5900`. Preveja os três campos e rode `./m pacotes 480`. Confira o retorno com `echo "$?"`. Por que o defeito aparece em uma amostra de oito mesmo quando pedimos milhões de visitas?

O controle roda antes da medição. Os três pacotes com dois livros caros somem. A primeira divergência é `Testados = 8, Cabem = 4, Soma = 20100` com retorno 11. Restaure a comparação inclusiva. Exija os três números originais na amostra e no lote grande. Ganho de velocidade sem essa conferência poderia premiar uma perda de dados.

## A decisão da escola

1. A equipe quer só a quantidade de pacotes, com preços fixos por categoria. Como usaria uma terceira prateleira ordenada para reduzir o trabalho?
2. Uma exportação levou 12 segundos de parede e 0,3 segundo de CPU no cliente. A equipe quer paralelizar a formatação. Escreva a primeira medição que faria e uma evidência que mudaria sua decisão.

### Depois da tentativa

Para cada par das duas primeiras prateleiras, subtraia o preço parcial do teto. Na terceira, procure por busca binária a primeira posição **acima** do saldo. O índice dessa posição dá a quantidade que cabe, inclusive em caso de preços repetidos. Se todas couberem, use o tamanho da lista. Com ordenação prévia, a busca por par permite contar em ordem de `n² log n`. Para obter a soma também, mantenha somas dos primeiros k preços e some o custo do par multiplicado por k. Se cada pacote precisar ser emitido, haverá ainda o custo de escrever cada resultado. Mantemos a enumeração como referência verificável para estudar divisão de trabalho.

Na exportação, separe consulta, transformação e escrita. Pouca CPU no cliente é compatível com espera no servidor, disco, rede ou agendamento. Mediria cada trecho e também a atividade do serviço remoto. Consideraria dividir a transformação se ela passasse a dominar o custo local em uma carga representativa. Para as livrarias, vamos colocar um observador na outra ponta.

[Voltar ao sumário](Sum%C3%A1rio.md)
