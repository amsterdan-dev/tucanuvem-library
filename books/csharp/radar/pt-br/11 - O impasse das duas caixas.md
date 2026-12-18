# 11. O impasse das duas caixas

O caixa da entrada reserva a sala A e pede a B. O caixa do fundo acaba de reservar a B e pede a A. Ninguém consome CPU de forma perceptível, as duas tarefas usam `await` e a fila não anda. Se mais uma thread entrar no sistema, qual das salas ela pode liberar legitimamente?

## Leia o grafo de espera

Desenhe uma seta de um pedido para o recurso que ele aguarda e outra do recurso para o pedido que o detém. Cada recurso deste exercício tem uma única permissão.

```text
pedido 1 → B → pedido 2 → A → pedido 1
```

Para concluir, o pedido 1 precisa que o pedido 2 termine. Para terminar, o pedido 2 precisa que o pedido 1 conclua. A espera é assíncrona, mas a dependência continua existindo. Na análise clássica de [impasses com await](https://devblogs.microsoft.com/dotnet/are-deadlocks-still-possible-with-await/), procure quatro condições.

- Só um dono pode usar cada recurso por vez.
- Cada pedido conserva um recurso enquanto espera outro.
- O protocolo normal não toma de volta um recurso à força.
- Existe um ciclo fechado de dependências.

Se os pedidos puderem aguardar sem limite e não houver intervenção, nenhum dos dois avança. Há alternativas diferentes para remover uma condição. Podemos adquirir o conjunto por uma única operação, devolver tudo e tentar mais tarde ou obrigar todos os participantes a seguir uma ordem. A última solução permite manter os recursos independentes e é fácil de auditar se cada sala tiver uma identidade estável.

## Monte o ciclo e forneça uma saída de emergência

Retome o projeto do capítulo 10. Vamos usar semáforos de uma vaga. Uma região `lock` não admite `await` em seu corpo. Precisamos conservar uma permissão durante uma espera assíncrona e garantir a devolução em todos os caminhos.

**Arquivo `Radar/Caixas.cs`**

```csharp
static class Caixas
{
    public static async Task<int> Executar(bool circular)
    {
        using var a = new SemaphoreSlim(1, 1);
        using var b = new SemaphoreSlim(1, 1);
        using var sair = new CancellationTokenSource();
        var juntos = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        int entraram = 0, bloqueios = 0, feitos = 0;

        async Task Reservar(SemaphoreSlim um, SemaphoreSlim dois)
        {
            await um.WaitAsync(sair.Token);
            try
            {
                if (circular)
                {
                    if (Interlocked.Increment(ref entraram) == 2) juntos.SetResult();
                    await juntos.Task.WaitAsync(sair.Token);
                }
                else await Task.Yield();

                Task segunda = dois.WaitAsync(sair.Token);
                if (circular && !segunda.IsCompleted &&
                    Interlocked.Increment(ref bloqueios) == 2)
                    sair.Cancel();
                await segunda;
                try
                {
                    sair.Token.ThrowIfCancellationRequested();
                    Interlocked.Increment(ref feitos);
                }
                finally { dois.Release(); }
            }
            finally { um.Release(); }
        }

        sair.CancelAfter(TimeSpan.FromSeconds(5));
        var par = Task.WhenAll(Reservar(a, b), circular ? Reservar(b, a) : Reservar(a, b));
        try { await par; }
        catch (OperationCanceledException) when (sair.IsCancellationRequested) { }
        Console.WriteLine($"esperas={bloqueios} feitos={feitos} livres={a.CurrentCount + b.CurrentCount}");
        if (a.CurrentCount + b.CurrentCount != 2) return 27;
        if (bloqueios == 2 && par.IsCanceled && feitos == 0) return 26;
        return feitos == 2 && par.IsCompletedSuccessfully ? 0 : 27;
    }
}
```

A função local recebe os recursos na ordem em que vai tentar adquiri-los. Há um `try/finally` para cada aquisição bem-sucedida. Uma espera cancelada antes de conseguir a segunda permissão passa apenas pela devolução da primeira. Se a permissão for concedida perto do cancelamento, conferimos o token dentro da segunda região, antes de registrar a operação. Assim evitamos contar como venda uma intervenção destinada somente a desfazer o ensaio.

Em `ciclo`, o primeiro participante só avança quando o segundo conseguiu a outra sala. Ambos conservam a primeira. Cada tentativa de adquirir a segunda devolve uma tarefa pendente. O segundo registro de bloqueio dispara a saída de emergência. As devoluções ocorrem pelos dois `finally`. Existe também um prazo de segurança de cinco segundos. Se apenas ele vencer, sem as duas esperas comprovadas, a prova não vale.

O modo `ordem` pede A e depois B para ambos. `Task.Yield` cria uma oportunidade de intercalar as execuções depois da aquisição inicial. Não precisamos garantir que haverá uma troca de thread. O argumento de correção é outro. Se todas as dependências forem de um identificador menor para um maior, voltar ao menor exigiria ao menos uma aquisição proibida. O ciclo não fecha.

Por que retiramos o encontro obrigatório nesse modo? O segundo participante não pode ter A enquanto o primeiro ainda a possui. Exigir que os dois detenham a primeira permissão ao mesmo tempo faria o próprio instrumento introduzir uma espera impossível.

**Em `Radar/Program.cs`, substitua**

```csharp
Console.Error.WriteLine("Uso: ambiente [esperado] | pacotes n | fila | pausa pronta|pendente | encontro fila|juntas | paralelo n grau | falhas primeira|todas | cancelar local|usuario|prazo | limite reter|liberar | vaga ler|trocar");
```

**Por**

```csharp
if (args is ["caixas", "ciclo" or "ordem"])
    return await Caixas.Executar(args[1] == "ciclo");

Console.Error.WriteLine("Uso: ambiente [esperado] | pacotes n | fila | pausa pronta|pendente | encontro fila|juntas | paralelo n grau | falhas primeira|todas | cancelar local|usuario|prazo | limite reter|liberar | vaga ler|trocar | caixas ciclo|ordem");
```

## Leia os três contadores

```bash
# Máquina A
docker compose run --rm -T dev dotnet run --project Radar -c Release -- caixas ciclo
echo "$?"
docker compose run --rm -T dev dotnet run --project Radar -c Release -- caixas ordem
echo "$?"
```

O controle devolve 26 com `esperas=2 feitos=0 livres=2`. A prova observou as duas dependências antes de intervir. Se o laboratório esperasse um tempo fixo e declarasse qualquer atraso um impasse, uma máquina lenta também passaria no teste.

Na ordem comum, exija `esperas=0 feitos=2 livres=2` e código 0. O contador `esperas` mede somente as tentativas pendentes da **segunda** aquisição no modo circular. Não conclua que o segundo caixa passou por A sem aguardar. O retorno 27 denuncia um cenário incompleto ou uma permissão que não voltou.

**Em `m`, substitua**

```bash
  help) echo "ambiente | pacotes | fila | pausa | encontro | paralelo | falhas | cancelar | limite | vaga | dotnet | shell | down" ;;
```

**Por**

```bash
  help) echo "ambiente | pacotes | fila | pausa | encontro | paralelo | falhas | cancelar | limite | vaga | caixas | dotnet | shell | down" ;;
  caixas) radar caixas "$@" ;;
```

```bash
# Máquina A
./m caixas ciclo
echo "$?"
./m caixas ordem
echo "$?"
```

Uma ordem global reduz a liberdade de aquisição. Se consultar a sala B for muito frequente e demorado, um pedido pode segurar A enquanto espera. Em alguns domínios compensa reservar atomicamente as duas em um único inventário. Em outros, a reserva provisória precisa de validade, identidade e compensação explícitas. Nenhum desses cuidados cabe automaticamente a um semáforo em memória.

## A regra resiste a três salas?

1. Desenhe o ciclo A depois B, B depois C e C depois A. Onde aplicaria a correção? E se um pedido trouxer A duas vezes?
2. Uma equipe solta tudo quando não consegue a segunda sala e tenta de novo imediatamente. Os dois caixas repetem o mesmo movimento sem concluir. O que você mediria?

### Depois da tentativa

Ordene o conjunto antes de tomar qualquer recurso. A última aquisição passa a pedir A antes de C. Valide a duplicidade antes de entrar. Se o recurso é único, solicitar duas vezes a própria vaga pode fazer uma operação esperar por si mesma. Se a repetição representa quantidade, modele capacidade e quantidade como tais.

Quando há atividade contínua, mas nenhuma conclusão, procure um *livelock*. Compare tentativas, liberações, tempo por pedido e conclusões úteis. Um recuo com variação e limite pode desfazer a sincronização acidental. Ele não assegura justiça. Uma fila com ordem explícita pode ser preferível se o mesmo caixa perde sempre. Se os recursos estiverem livres e ainda assim ninguém executar o trabalho pronto, passe a investigar os trabalhadores.

[Voltar ao sumário](Sum%C3%A1rio.md)
