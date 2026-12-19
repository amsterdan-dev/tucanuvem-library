# 5. Duas esperas e uma fila

Ana deixou duas pessoas conferindo remessas. As duas aguardam uma ligação. Chega alguém que só quer saber se o balcão está aberto. Se todos continuarem junto ao telefone sem poder atender, a pergunta mais barata da manhã fica na fila.

Nesse caso, olhar o total no fim dá uma falsa sensação de segurança. Vamos verificar se uma terceira operação consegue avançar **antes** da ligação.

## Reduza o balcão de propósito

O .NET mantém um conjunto de trabalhadores reutilizáveis, o `ThreadPool`. É mais barato entregar uma operação curta a um trabalhador disponível do que criar uma thread para cada pedido. Em condições comuns o runtime ajusta o tamanho do conjunto. Se bloquearmos trabalhadores em número suficiente, o ajuste pode demorar justamente quando há mais gente esperando.

Em `aulas/05.cs`, imponha dois trabalhadores apenas no processo desta aula. Salve os limites originais e prepare uma saída que sempre solte as esperas. Sem essa saída, o experimento poderia precisar de um dos dois trabalhadores presos para libertar os próprios colegas.

```csharp
static partial class Esteira
{
    public static Task Aula05(bool erro, string[] args)
    {
        ThreadPool.GetMaxThreads(out int teto, out int io);
        ThreadPool.GetMinThreads(out int piso, out int minIo);
        if (!ThreadPool.SetMinThreads(2, minIo) || !ThreadPool.SetMaxThreads(2, io))
            throw new Exception("não foi possível limitar o ensaio");
        using var entraram = new CountdownEvent(2);
        var liberar = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        Task[] lotes = Enumerable.Range(0, 2).Select(_ => Task.Run(async () =>
        {
            entraram.Signal();
            if (erro) liberar.Task.GetAwaiter().GetResult();
            else await liberar.Task;
        })).ToArray();

        bool cedo;
        Task sonda;
        try
        {
            if (!entraram.Wait(5000)) throw new Exception("trabalhadores ausentes");
            sonda = Task.Run(() => 1);
            cedo = sonda.Wait(1000);
            if (args.Contains("plantao")) Thread.Sleep(45000);
            Console.WriteLine($"pulso={cedo} fila={ThreadPool.PendingWorkItemCount}");
        }
        finally
        {
            liberar.SetResult();
            ThreadPool.SetMaxThreads(teto, io);
            ThreadPool.SetMinThreads(piso, minIo);
        }
        Task.WaitAll(lotes);
        sonda.GetAwaiter().GetResult();
        Exigir(cedo, "trabalhadores ocupados");
        return Task.CompletedTask;
    }
}
```

## Execute na ordem dos acontecimentos

1. `Task.Run` agenda os dois corpos no conjunto. Cada um sinaliza que entrou. `CountdownEvent` permite que a linha principal espere as duas chegadas.
2. Ambos encontram o mesmo portão fechado. No modo correto, `await` deixa o trabalhador disponível. No defeituoso, `GetResult` precisa permanecer ali até obter a resposta.
3. A sonda entra na fila. Seu único trabalho é devolver 1. A linha principal, fora dos dois postos em disputa, lhe dá um segundo.
4. `finally` abre o portão e restaura os limites. Só então esperamos o término de tudo. Até a versão que perdeu o prazo consegue terminar.

```bash
docker compose run --rm -T dev bash montar 05 aula
docker compose run --rm -T dev bash montar 05 erro

./m aula 05
./m erro 05
docker compose run --rm -T dev bash validar 05
```

Na preparação, vimos `pulso=False fila=1` na falha e `pulso=True fila=0` na recuperação. A contagem da fila é uma fotografia que pode mudar entre duas instruções. O julgamento usa o prazo da sonda. Se o computador estiver tão sobrecarregado que falhe até o modo correto, repita em repouso. A aula controla quantos postos existem, sem controlar o agendamento da máquina inteira.

## Uma espera legítima no lugar errado

Por que usamos `Wait` no próprio teste? Precisamos de um observador independente que segure o relógio e libere a saída mesmo quando o conjunto inteiro está ocupado. Esse observador é a linha principal de um programa de console. Copiar a mesma espera para cada requisição de uma API faria os observadores disputarem os recursos que deveriam medir.

O nome desse quadro é *starvation*, ou esgotamento de trabalhadores disponíveis. Uma fila longa sozinha também combina com uma CPU saturada de cálculos. Para distinguir as hipóteses, examine amostras das pilhas, uso de CPU e evolução da fila. O [roteiro de diagnóstico da Microsoft](https://learn.microsoft.com/en-us/dotnet/core/diagnostics/debug-threadpool-starvation) mostra como localizar esperas síncronas entre os chamadores. Aumentar o mínimo de threads pode alterar o sintoma e conservar o desperdício.

## A proposta do atendente

Alguém sugere colocar `GetResult` dentro de mais um `Task.Run` e aguardar essa tarefa. Qual posto deixa de ficar ocupado?

**Análise.** O primeiro pode voltar ao conjunto. O novo trabalho ainda precisa de um trabalhador inteiro para ficar parado. Sob carga, transferimos o bloqueio para a própria fila. Se a operação já oferece uma tarefa, podemos aguardá-la diretamente. Resta evitar que cada trabalhador livre aproveite a folga para trazer o arquivo inteiro de uma vez.

---

[O preço ainda não chegou](04%20-%20O%20pre%C3%A7o%20ainda%20n%C3%A3o%20chegou.md) · [Sumário](Sum%C3%A1rio.md) · [A quarta linha ficou para quem](06%20-%20A%20quarta%20linha%20ficou%20para%20quem.md)
