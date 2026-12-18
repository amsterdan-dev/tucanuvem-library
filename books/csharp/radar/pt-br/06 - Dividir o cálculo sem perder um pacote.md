# 6. Dividir o cálculo sem perder um pacote

Agora a escola quer testar 480 títulos por prateleira. As três consultas já podem ficar pendentes ao mesmo tempo. Mas não há livraria para esperar nas 110.592.000 combinações. Cada uma exige trabalho local.

Davi propõe criar uma tarefa por pacote. Antes de escrever código, estime o tamanho de um array com uma referência de oito bytes por combinação. Só as referências custariam 884.736.000 bytes, cerca de 844 MiB, num processo com referências desse tamanho. Ainda faltariam as tarefas e o trabalho para agendá-las. Precisamos de uma unidade melhor.

## Divida o espaço das escolhas

Cada pacote tem uma e apenas uma primeira escolha `a`. Vamos usar essa escolha como índice de uma fatia. Dentro dela, as posições `b` e `c` percorrem as duas prateleiras inteiras. Em vez de mais de cem milhões de unidades entregues ao agendador, teremos 480 iterações externas. O runtime ainda pode agrupá-las internamente.

Para `n = 2`, reencontre a conta do capítulo 2.

| Fatia | Combinações | Testadas | Aceitas | Soma das aceitas |
| --- | --- | --- | --- | --- |
| `[0,1)` | 000, 001, 010, 011 | 4 | 4 | 20800 |
| `[1,2)` | 100, 101, 110, 111 | 4 | 3 | 17000 |
| Total | | 8 | 7 | 37800 |

Há dois argumentos de correção. **Cobertura** significa que toda combinação pertence à fatia indicada pelo primeiro índice. **Exclusividade** significa que a mesma combinação não pertence a duas fatias. Se a primeira fatia terminasse em 1 inclusive, teríamos violado o segundo requisito. Se a segunda começasse em 2, teríamos violado o primeiro.

Poderíamos incrementar três totais compartilhados a cada pacote. Isso exigiria proteger atualizações concorrentes na região mais frequente do cálculo. Em vez disso, cada iteração mantém seus contadores locais em `Pacotes.Contar` e publica um único resumo em sua posição no array. Ao final, um só fluxo percorre o array e soma os resultados. Chamamos essa combinação de **redução**. Ela acrescenta trabalho sequencial proporcional a `n` e memória para os resumos. É uma troca razoável aqui porque cada fatia já executa `n²` visitas.

## Distribua, espere e reduza

Retome o projeto do capítulo 5. A classe a seguir reaproveita o cálculo e o relógio do segundo capítulo.

**Arquivo `Radar/Divisao.cs`**

```csharp
static class Divisao
{
    static Resumo EmFatias(int n, int grau)
    {
        var fatias = new Resumo[n];
        var opcoes = new ParallelOptions { MaxDegreeOfParallelism = grau };
        Parallel.For(0, n, opcoes, a =>
        {
            fatias[a] = Pacotes.Contar(n, a, a + 1);
        });

        long testados = 0, cabem = 0, soma = 0;
        foreach (var parte in fatias)
        {
            testados += parte.Testados;
            cabem += parte.Cabem;
            soma += parte.Soma;
        }
        return new(testados, cabem, soma);
    }

    public static int Comparar(int n, int grau)
    {
        var amostra = EmFatias(2, grau);
        if (amostra != new Resumo(8, 7, 37800))
        {
            Console.Error.WriteLine($"Fatia incorreta: {amostra}");
            return 18;
        }
        _ = Pacotes.Contar(64, 0, 64);
        _ = EmFatias(64, grau);
        Console.WriteLine($"n={n} grau={grau} processadores={Environment.ProcessorCount}");

        Resumo Direto() => Relogio.Medir("direto", () => Pacotes.Contar(n, 0, n));
        Resumo Dividido() => Relogio.Medir("fatias", () => EmFatias(n, grau));
        for (int rodada = 1; rodada <= 6; rodada++)
        {
            Console.WriteLine($"rodada={rodada}");
            Resumo direto, dividido;
            if (rodada % 2 == 1)
            {
                direto = Direto();
                dividido = Dividido();
            }
            else
            {
                dividido = Dividido();
                direto = Direto();
            }
            if (direto != dividido || direto.Testados != (long)n * n * n)
            {
                Console.Error.WriteLine($"Divergência: {direto} / {dividido}");
                return 19;
            }
            Console.WriteLine($"iguais {direto}");
        }
        return 0;
    }
}
```

[Parallel.For](https://learn.microsoft.com/en-us/dotnet/api/system.threading.tasks.parallel.for?view=net-10.0) inclui o limite inferior e exclui o superior. `a` identifica uma iteração, sem compromisso com o número da thread. A biblioteca decide a distribuição. A thread que chamou também pode participar. O retorno normal do laço, neste código sem interrupção antecipada, indica que as iterações terminaram. Só então lemos `fatias`.

Imagine o trabalhador X calculando `a = 7` e o trabalhador Y calculando `a = 9`. Cada um escreve em uma posição distinta. Se Y terminar antes, o índice continua identificando o resultado. Não há uma lista comum recebendo `Add` de vários lados. Também não dependemos de a escrita de todo o `Resumo` ser atômica. Não há leitor daquela posição durante o preenchimento. Mudar qualquer uma dessas premissas obriga a revisar o raciocínio.

[MaxDegreeOfParallelism](https://learn.microsoft.com/en-us/dotnet/api/system.threading.tasks.paralleloptions.maxdegreeofparallelism?view=net-10.0) fornece um teto para operações concorrentes deste laço. Grau dois permite que haja duas iterações em execução ao mesmo tempo. É possível observar menos. A configuração não reserva dois núcleos, nem limita todos os laços de um serviço somados. Dez requisições com esse mesmo teto concorrem pelos recursos do processo.

A operação é síncrona. Quando `Comparar` chega à redução, o trabalho das fatias já terminou. Colocar uma função `async` nessa sobrecarga que espera um `Action<int>` pode gerar `async void` e liberar o laço antes da conclusão da parte assíncrona. Para percorrer uma coleção com operações assíncronas e limite, considere `Parallel.ForEachAsync`. Para nossos três preços, as tarefas explícitas do capítulo 5 continuam fáceis de acompanhar.

## Prepare um controle que possa perder

`Direto` executa a versão de referência inteira. `Dividido` inclui criar o array, distribuir, aguardar e reduzir. Medir apenas o trecho interno esconderia parte do custo que a escola terá de pagar. Os dois usam os mesmos preços, tamanho, critério e tipo de contador. Há um aquecimento pequeno de cada caminho antes da disputa.

As seis rodadas alternam a ordem. Isso distribui parte do efeito de executar primeiro. Não elimina aquecimento, recompilação em camadas, variação de frequência, interferência de outros processos ou diferença entre núcleos. Mantenha o mesmo computador, feche outros testes pesados e registre a cota e a contagem de processadores. Para uma decisão de capacidade, repita em várias execuções independentes e em carga representativa.

**Em `Radar/Program.cs`, substitua**

```csharp
Console.Error.WriteLine("Uso: ambiente [esperado] | pacotes n | fila | pausa pronta|pendente | encontro fila|juntas");
```

**Por**

```csharp
if (args is ["paralelo", var quantidade, var limite]
    && int.TryParse(quantidade, out int itens) && itens is >= 2 and <= 640
    && int.TryParse(limite, out int grau) && grau is >= 1 and <= 8)
    return Divisao.Comparar(itens, grau);

Console.Error.WriteLine("Uso: ambiente [esperado] | pacotes n | fila | pausa pronta|pendente | encontro fila|juntas | paralelo n grau");
```

`n` vem primeiro, depois o grau. O máximo de oito é uma escolha de contenção do ensaio. O menor caso verifica o resultado manual. O grau um mantém a estrutura das fatias, mas impede que o laço progrida em várias iterações simultaneamente. Ele ajuda a separar a mudança de algoritmo da distribuição entre trabalhadores.

```bash
# Máquina A
docker compose run --rm -T dev dotnet run --project Radar -c Release -- paralelo 2 2
docker compose run --rm -T dev dotnet run --project Radar -c Release -- paralelo 480 1
docker compose run --rm -T dev dotnet run --project Radar -c Release -- paralelo 480 2
echo "$?"
```

Exija seis linhas iniciadas por `iguais` e retorno 0 em cada caso. Para `480` procure sempre `Testados = 110592000, Cabem = 6312574, Soma = 35031924984`. A amostra incorreta termina com 18. Uma divergência no lote maior termina com 19. O teste aceita qualquer tempo. Um resultado correto pode levar mais tempo na versão paralela.

**Em `m`, substitua**

```bash
  help) echo "ambiente | pacotes | fila | pausa | encontro | dotnet | shell | down" ;;
```

**Por**

```bash
  help) echo "ambiente | pacotes | fila | pausa | encontro | paralelo | dotnet | shell | down" ;;
  paralelo) radar paralelo "$@" ;;
```

```bash
# Máquina A
RADAR_CPUS=1 ./m paralelo 480 2
./m paralelo 480 2
./m paralelo 480 0
echo "$?"
./m encontro juntas
```

O terceiro comando testa a validação dos argumentos e deve retornar 2. O último repete a prova de I/O. Se você tiver deixado `RADAR_CPUS` exportada, o segundo comando usará aquele valor. Anote a cota efetiva com `./m ambiente`.

## Leia os resultados antes de recomendar um grau

Na bancada Linux x64 com Intel Core i5-1235U, SDK 10.0.405, runtime 10.0.16 e Release, anotamos o tempo decorrido em milissegundos para 480 opções. Cada linha da tabela é uma execução separada com seis rodadas. Os intervalos são os menores e maiores tempos, seguidos pela mediana. A cota padrão era duas CPUs.

| Cota | Grau | Direto, intervalo | Mediana | Fatias, intervalo | Mediana |
| --- | --- | --- | --- | --- | --- |
| 2 | 1 | 113,0 a 175,2 | 143,00 | 114,9 a 125,3 | 121,20 |
| 2 | 2 | 112,7 a 115,0 | 114,65 | 56,2 a 60,7 | 57,15 |
| 1 | 2 | 112,6 a 131,0 | 124,95 | 79,3 a 181,4 | 132,55 |
| 2, repetição | 2 | 112,6 a 164,1 | 137,45 | 59,3 a 67,5 | 61,25 |

Refaça a segunda linha. Os seis tempos das fatias, em ordem crescente, foram 56,2, 56,3, 56,5, 57,8, 58,2 e 60,7. A mediana de seis valores é a média dos dois centrais, 57,15. A segunda casa veio da operação aritmética. O programa imprimiu uma casa. A razão de medianas `114,65 / 57,15` é cerca de 2. Isso descreve esta série sob estas condições.

Na primeira rodada dessa série, o direto usou 113,3 ms de CPU em 113,6 ms de parede. Em fatias foram 116,2 ms de CPU em 58,2 ms de parede. O quociente próximo de dois no segundo caso é evidência de trabalho simultâneo no processo. O tempo total de CPU até aumentou um pouco. Quem promete reduzir pela metade a conta de processamento com base no tempo de resposta está trocando de medida.

Há dois resultados incômodos que merecem ficar na tabela.

- Com grau um, as fatias ganharam pela mediana, embora não houvesse paralelismo no laço. Os tempos do direto variaram muito. A própria forma de chamar o método mudou. Atribuir esse ganho a mais trabalhadores seria contradizer o controle. Repita e investigue o código gerado e a carga da máquina antes de explicar a diferença.
- Com cota um, as fatias alternaram rodadas curtas e longas. A soma das seis foi 788,1 ms, contra 736,1 ms no direto. O orçamento agregado do capítulo 1 permite consumo concentrado seguido de espera. Para confirmar limitação por cota numa máquina específica, seria preciso acompanhar também os contadores de limitação do grupo em `cpu.stat` durante o ensaio. A oscilação sozinha não identifica a causa.

Mesmo com duas CPUs, há trabalho que permanece sequencial. Se em um pedido de 100 ms apenas 60 ms puderem ser divididos perfeitamente entre dois trabalhadores, o melhor tempo nesse modelo é 40 + 30 = 70 ms antes dos custos de divisão. O ganho ideal para o pedido inteiro seria de aproximadamente 1,43 vez. Esse limite explica por que medir somente o laço não basta para prometer o tempo da tela.

## Tire uma fatia e observe a perda

Na cópia, troque `Parallel.For(0, n, opcoes,` por `Parallel.For(0, n - 1, opcoes,` e rode `./m paralelo 480 2`. Preveja qual linha da tabela de duas opções sobreviverá. Leia `echo "$?"` e restaure o limite.

Com `n = 2`, o limite exclusivo passa a ser 1. Só a fatia zero roda. A posição não preenchida contém o valor padrão do tipo, com campos zerados. A redução ainda termina normalmente e o teste detecta `Testados = 4, Cabem = 4, Soma = 20800`. Espere 18. Restaure a chamada, exija seis comparações iguais e confirme que o resultado confere com `./m pacotes 480`. A comparação com uma referência sequencial ajuda a localizar defeitos de divisão. Uma regra de preço errada compartilhada pelas duas versões poderia escapar. Conserve também a conta manual independente.

## O parecer para a feira

1. Para apenas oito pacotes, escolheria o laço dividido? Que conclusão tiraria de dois tempos impressos como `0.0`?
2. Ao meio-dia, vinte escolas podem pedir a análise simultaneamente. A cota é duas CPUs. Defenda uma política para o lote único da madrugada e outra para o horário de pico. Registre risco, alternativa e condição para rever a escolha.

### Depois da tentativa

Para oito visitas, prefira o caminho simples. Dois zeros arredondados não demonstram custo idêntico. A alocação e a coordenação podem superar o trabalho útil. A documentação sobre [armadilhas do paralelismo](https://learn.microsoft.com/en-us/dotnet/standard/parallel-programming/potential-pitfalls-in-data-and-task-parallelism) ajuda a formular o próximo teste.

Para um lote isolado, o grau dois merece uma tentativa nessa máquina se a prioridade for terminar cedo. Para muitos pedidos, comece com um limite global de cálculos ativos e compare o sequencial por pedido com poucos lotes divididos. Meça espera na fila, tempo de resposta das escolas mais lentas, conclusões por segundo e CPU total. Se a cota cair ou a fila crescer, reveja a escolha. Se a escola só precisar contar, teste também a alternativa de busca do capítulo 2.

A primeira etapa do Radar termina com duas decisões independentes. As três consultas foram sobrepostas porque cada uma podia esperar a loja sem depender das outras. O cálculo foi dividido porque conseguimos demonstrar cobertura, exclusividade e igualdade com o resultado anterior. Antes de liberar um painel para muitas escolas, falta decidir como reagir a falhas, desistências e excesso de trabalho.

```bash
# Máquina A
./m down
```

Os programas e servidores temporários terminam com os comandos. Os arquivos permanecem no computador. Para retomar, confira `./m help`, `./m pacotes 2` e `./m encontro juntas`.

[Voltar ao sumário](Sum%C3%A1rio.md)
