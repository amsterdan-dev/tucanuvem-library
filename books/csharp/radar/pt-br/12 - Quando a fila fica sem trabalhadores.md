# 12. Quando a fila fica sem trabalhadores

A feira vendeu dois pacotes. As duas escolas aguardam autorização de pagamento. Outra pessoa só quer imprimir um recibo. O recibo já está pronto, a impressora funciona e a CPU tem folga. Mesmo assim, ninguém o entrega.

Antes de ler o programa, desenhe duas cadeiras e três cartões. Um cartão é o trabalho de pedir a autorização. Outro faz o mesmo para a segunda escola. O terceiro é entregar o recibo. Se os dois primeiros atendentes precisarem ficar sentados olhando para o telefone até ele tocar, quem pegará o terceiro cartão?

## Uma fila diferente

No capítulo 9 nós pusemos as consultas à espera de uma permissão. Agora a fila pertence ao runtime. O `ThreadPool` é um conjunto de threads que, entre outras coisas, executa tarefas enfileiradas por `Task.Run`. Uma thread pode atender muitos pedidos ao longo da vida. Enquanto fica bloqueada em uma espera síncrona, perde a oportunidade de pegar outro trabalho. Pode passar quase todo o segundo sem gastar CPU.

Ao encontrar um `await` incompleto, o método registra como prosseguir e devolve o controle. Se a pilha de chamadas também puder retornar, a thread volta a ficar disponível. A autorização permanece pendente. Quando chegar, a continuação ainda precisará de uma oportunidade de execução. Essa última frase explica por que combinar código assíncrono com chamadas bloqueantes pode prejudicar até as rotas que usam `await` corretamente.

Um processo costuma ajustar a quantidade de trabalhadores. Seria difícil reproduzir a mesma fila em todos os computadores apenas acrescentando clientes. Vamos restringir **este processo descartável** a dois trabalhadores. Preserve os limites de E/S e deixe o observador na thread inicial, fora do conjunto que vai investigar. Rode cada modo em uma invocação nova. Nunca coloque essa alteração global no início de uma API para ajustar o desempenho.

**Arquivo `Radar/Trabalhadores.cs`**

```csharp
static class Trabalhadores
{
    public static int Observar(bool bloquear)
    {
        if (Thread.CurrentThread.IsThreadPoolThread) return 29;
        ThreadPool.GetMinThreads(out _, out int minIO);
        ThreadPool.GetMaxThreads(out _, out int maxIO);
        if (!ThreadPool.SetMinThreads(1, minIO) || !ThreadPool.SetMaxThreads(2, maxIO))
            return 29;

        using var iniciados = new CountdownEvent(2);
        using var liberar = new ManualResetEventSlim(false);
        using var entregue = new ManualResetEventSlim(false);
        var resposta = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        Task Atender() => Task.Run(async () =>
        {
            iniciados.Signal();
            if (bloquear) liberar.Wait();
            else await resposta.Task;
        });

        Task um = Atender(), dois = Atender();
        Task? recibo = null;
        try
        {
            if (!iniciados.Wait(TimeSpan.FromSeconds(5))) return 29;
            recibo = Task.Run(() => entregue.Set());
            bool chegou = entregue.Wait(TimeSpan.FromSeconds(1));
            ThreadPool.GetAvailableThreads(out int livres, out _);
            long fila = ThreadPool.PendingWorkItemCount;
            Console.WriteLine($"recibo={chegou} livres={livres} fila={fila}");
            if (!chegou && livres == 0 && fila >= 1) return 28;
            return chegou ? 0 : 29;
        }
        finally
        {
            liberar.Set();
            resposta.TrySetResult();
            Task.WaitAll(um, dois, recibo ?? Task.CompletedTask);
            Console.WriteLine($"após abertura recibo={entregue.IsSet}");
        }
    }
}
```

O primeiro sinal significa “o segundo atendimento começou”. Ele não exige que os atendimentos tenham terminado. Por isso a contagem vem antes das esperas. O segundo sinal libera quem usou `Wait`. A tarefa `resposta` libera quem usou `await`. O terceiro evento, `entregue`, pertence ao recibo. Se o observador também tivesse que entrar na fila do pool para abrir as portas, o próprio instrumento poderia ficar preso.

**Em `Radar/Program.cs`, substitua**

```csharp
Console.Error.WriteLine("Uso: ambiente [esperado] | pacotes n | fila | pausa pronta|pendente | encontro fila|juntas | paralelo n grau | falhas primeira|todas | cancelar local|usuario|prazo | limite reter|liberar | vaga ler|trocar | caixas ciclo|ordem");
```

**Por**

```csharp
if (args is ["pool", "bloquear" or "aguardar"])
    return Trabalhadores.Observar(args[1] == "bloquear");

Console.Error.WriteLine("Uso: ambiente [esperado] | pacotes n | fila | pausa pronta|pendente | encontro fila|juntas | paralelo n grau | falhas primeira|todas | cancelar local|usuario|prazo | limite reter|liberar | vaga ler|trocar | caixas ciclo|ordem | pool bloquear|aguardar");
```

## Faça a previsão em duas colunas

Anote, para cada modo, se o recibo pode chegar **antes** da abertura e se deve chegar **depois** dela. O segundo instante é o controle. Se o recibo nunca vier, talvez a ação nem tenha sido agendada. O `finally` abre os dois caminhos e reúne as tarefas inclusive quando o método já escolheu um código de saída. A espera síncrona final é deliberada na thread externa do laboratório.

```bash
# Máquina A
docker compose run --rm -T dev dotnet run --project Radar -c Release -- pool bloquear
echo "$?"
docker compose run --rm -T dev dotnet run --project Radar -c Release -- pool aguardar
echo "$?"
```

Uma rodada produziu estas linhas, separadas aqui pelo código de saída.

```text
recibo=False livres=0 fila=1
após abertura recibo=True
28
recibo=True livres=1 fila=0
após abertura recibo=True
0
```

Leia primeiro as linhas do modo bloqueado. Os dois trabalhadores estavam ocupados. Já havia trabalho enfileirado quando o observador desistiu de esperar pelo recibo. Bastou abrir o evento para a entrega ocorrer. Esse conjunto de indícios sustenta a hipótese de escassez de trabalhadores, chamada de *starvation*. No impasse das caixas havia um ciclo de dependências. Aqui o recibo independe dos dois pagamentos. Falta alguém disponível para executá-lo.

Na segunda rodada, as duas autorizações também continuavam pendentes quando o recibo chegou. Quem mudou de estado foi o trabalhador. Não exija exatamente um livre. A ação pode sinalizar a entrega antes de a thread terminar de retornar ao pool. `GetAvailableThreads` mede a diferença em relação ao teto e `PendingWorkItemCount` conta itens aguardando no pool, inclusive outros trabalhos do processo. As duas leituras são amostras em momentos diferentes. O contador de fila tampouco inclui clientes parados em qualquer fila externa.

Um segundo é uma janela de observação. Uma máquina suspensa durante a prova pode alterar o resultado. O código 29 indica que a configuração ou a observação esperada falhou. Confira o ambiente e repita antes de atribuir uma causa. O teto artificial torna uma consequência visível. Ele não estima quantos pedidos uma instalação normal suporta.

## Repetir a comparação

O atalho conserva a separação entre processos. Trocar o argumento e iniciar outra execução evita carregar o estado do experimento anterior.

**Em `m`, substitua**

```bash
  help) echo "ambiente | pacotes | fila | pausa | encontro | paralelo | falhas | cancelar | limite | vaga | caixas | dotnet | shell | down" ;;
```

**Por**

```bash
  help) echo "ambiente | pacotes | fila | pausa | encontro | paralelo | falhas | cancelar | limite | vaga | caixas | pool | dotnet | shell | down" ;;
  pool) radar pool "$@" ;;
```

```bash
# Máquina A
./m pool bloquear
echo "$?"
./m pool aguardar
echo "$?"
```

## No plantão

Imagine um serviço com latência crescente, fila persistente, número de threads subindo e CPU abaixo da cota. Colete uma série temporal e amostras das pilhas durante o problema. Procure várias requisições paradas em `.Result`, `Wait` ou chamadas síncronas de rede. Compare com um período saudável sob carga semelhante. Se as pilhas mostram cálculo e a CPU já consumiu a cota, volte à divisão de pacotes. Se a fila do pool está vazia e a fila de conexões está crescendo, investigue o recurso protegido.

A [investigação de starvation no .NET](https://learn.microsoft.com/en-us/dotnet/core/diagnostics/debug-threadpool-starvation) mostra como cruzar esses sinais. A [documentação de SetMaxThreads](https://learn.microsoft.com/en-us/dotnet/api/system.threading.threadpool.setmaxthreads?view=net-10.0) explica por que alterar o teto pode impedir o progresso de trabalhos independentes.

## Sua vez

Uma colega sugere `await Task.Run(() => liberar.Wait())` no lugar de `liberar.Wait()`. Siga cada cartão no papel. A thread que recebeu a chamada ficou disponível? Quantas threads precisam ficar paradas enquanto as duas respostas não vêm? Como a ordem de chegada do recibo poderia enganar o teste?

### Depois da tentativa

A chamada externa pode devolver a thread, mas cada espera foi entregue a outro trabalhador do mesmo pool. Se ambas começarem primeiro, continuam faltando duas cadeiras. Se o recibo passar à frente de uma delas, ele pode chegar cedo por acaso. Para testar a hipótese, ponha a contagem dentro da ação bloqueante e só agende o recibo quando as duas ações entrarem. Restaure o código acima. A correção para a autorização é usar a operação de E/S assíncrona em toda a cadeia. O próximo problema será limitar quanto trabalho admitimos mesmo quando esperar custa pouca CPU.

[Voltar ao sumário](Sum%C3%A1rio.md)
