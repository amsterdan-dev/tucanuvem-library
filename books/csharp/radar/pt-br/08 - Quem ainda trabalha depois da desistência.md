# 8. Quem ainda trabalha depois da desistência?

Lia fecha a consulta para corrigir o endereço. No terminal, a espera acabou. No balcão, alguém continua separando livros. O que exatamente foi cancelado?

Desenhe duas linhas de tempo, uma para o cliente e outra para a origem. Marque quando a origem entra em atividade, quando o cliente pede a interrupção e quando a origem libera o recurso. Em qual dessas marcas você voltaria a oferecer a vaga?

## Cancelar tem um alcance

O [cancelamento do .NET](https://learn.microsoft.com/en-us/dotnet/standard/threading/cancellation-in-managed-threads) é cooperativo. Uma `CancellationTokenSource` emite o sinal. O `CancellationToken` permite observá-lo. O consumidor precisa usá-lo em uma operação que aceite interrupção ou consultar o token em pontos seguros. O sinal não interrompe à força uma linha de código.

| Chamada | Compromisso |
| --- | --- |
| `pedido.WaitAsync(token)` | Limitar quanto eu espero pela tarefa |
| `cliente.GetAsync(url, token)` | Pedir ao transporte que cancele a operação do cliente |
| `await trabalho.WaitAsync(abortado)` no servidor | Deixar de aguardar o trabalho ao perceber a desconexão |

Na última linha ainda é preciso perguntar quem é dono do trabalho. Uma busca compartilhada por duas pessoas pode ter motivo para continuar depois que uma sair. Uma consulta de banco exclusiva daquele pedido deve receber o token até a operação de I/O, quando o provedor o admite. Se a gravação já ocorreu, cancelar a resposta não estorna a compra.

![O cliente desiste. Se só a espera local foi cancelada, a origem continua ativa até a limpeza. Com propagação, esperamos o fim na origem antes de limpar.](imagens/dois-instantes.png)

## Separe desistência de prazo

Usaremos dois donos de sinal. O usuário pode cancelar e o relógio pode vencer. Uma fonte ligada aos dois acorda quando qualquer um deles dispara. Para classificar o motivo, guardamos as fontes individuais. Na simulação só uma dispara. Vamos anotar as duas marcas antes de dar um nome à causa. Se ambas estiverem acesas, registraremos a incerteza. Num sistema real os dois eventos podem ocorrer muito próximos. Ler os dois estados no final sem registrar os instantes não prova qual veio primeiro.

Retome a bancada do capítulo 7. Vamos segurar a origem em um portão controlado, em lugar de adivinhar em quanto tempo ela receberá o pedido.

**Arquivo `Radar/Desistencia.cs`**

```csharp
static class Desistencia
{
    static TaskCompletionSource Sinal() =>
        new(TaskCreationOptions.RunContinuationsAsynchronously);

    public static Task<int> Executar(string modo)
    {
        var entrou = Sinal();
        var terminou = Sinal();
        var limpar = Sinal();
        int ativos = 0, canceladas = 0;
        return Bancada.Rodar(app =>
        {
            app.MapGet("/espera", async (CancellationToken abortado) =>
            {
                Interlocked.Increment(ref ativos);
                entrou.TrySetResult();
                try
                {
                    await limpar.Task.WaitAsync(abortado);
                }
                catch (OperationCanceledException) when (abortado.IsCancellationRequested)
                {
                    Interlocked.Increment(ref canceladas);
                }
                finally
                {
                    Interlocked.Decrement(ref ativos);
                    terminou.TrySetResult();
                }
                return Results.NoContent();
            });
        }, async cliente =>
        {
            using var usuario = new CancellationTokenSource();
            using var prazo = new CancellationTokenSource();
            using var grupo = CancellationTokenSource.CreateLinkedTokenSource(
                usuario.Token, prazo.Token);
            var tokenHttp = modo == "local" ? CancellationToken.None : grupo.Token;
            var pedido = cliente.GetAsync("/espera", tokenHttp);
            try
            {
                await entrou.Task.WaitAsync(TimeSpan.FromSeconds(5));
                if (modo == "prazo") prazo.CancelAfter(TimeSpan.FromMilliseconds(100));
                else usuario.Cancel();
                try
                {
                    await pedido.WaitAsync(grupo.Token);
                    return 22;
                }
                catch (OperationCanceledException) when (grupo.IsCancellationRequested)
                {
                    bool saiu = usuario.IsCancellationRequested;
                    bool venceu = prazo.IsCancellationRequested;
                    Console.WriteLine($"usuario={saiu} prazo={venceu}");
                    Console.WriteLine((saiu, venceu) switch
                    {
                        (true, false) => "desistência",
                        (false, true) => "prazo",
                        _ => "causa indeterminada"
                    });
                }
                if (modo != "local") await terminou.Task.WaitAsync(TimeSpan.FromSeconds(5));
                Console.WriteLine($"origem ativa={ativos} canceladas={canceladas}");
                return ativos == 0 && canceladas == 1 ? 0 : 21;
            }
            finally
            {
                limpar.TrySetResult();
                try { using var resposta = await pedido; }
                catch (OperationCanceledException) when (tokenHttp.IsCancellationRequested) { }
                Console.WriteLine($"limpeza ativos={ativos}");
            }
        });
    }
}
```

Siga os três sinais.

1. `entrou` garante que o servidor já incrementou o contador. Cancelar antes desse marco poderia medir uma chamada que nem saiu do cliente.
2. `terminou` informa que a origem saiu do trecho monitorado. Esperamos esse sinal nos modos que propagam o cancelamento. Os cinco segundos são uma proteção do ensaio. O prazo que estamos testando é o de 100 ms **depois** da entrada, no modo `prazo`.
3. `limpar` permite encerrar a espera restante mesmo na versão defeituosa. O `finally` volta à tarefa original e observa seu resultado. Se ela produzir uma resposta, o `using` a descarta. Deixar de acompanhar essa tarefa esconderia um possível erro.

O parâmetro `CancellationToken` da rota Minimal API corresponde a [RequestAborted](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/use-http-context?view=aspnetcore-10.0#requestaborted). Ele pertence ao servidor. Nenhum objeto .NET atravessou o HTTP. O transporte transmite a interrupção da chamada e o servidor pode percebê-la. Um proxy que continue lendo da origem mesmo após perder o cliente mudaria a experiência. Por isso vamos conferir a reação na origem além do que o cliente viu.

**Em `Radar/Program.cs`, substitua**

```csharp
Console.Error.WriteLine("Uso: ambiente [esperado] | pacotes n | fila | pausa pronta|pendente | encontro fila|juntas | paralelo n grau | falhas primeira|todas");
```

**Por**

```csharp
if (args is ["cancelar", "local" or "usuario" or "prazo"])
    return await Desistencia.Executar(args[1]);

Console.Error.WriteLine("Uso: ambiente [esperado] | pacotes n | fila | pausa pronta|pendente | encontro fila|juntas | paralelo n grau | falhas primeira|todas | cancelar local|usuario|prazo");
```

## Observe o instante anterior à limpeza

```bash
# Máquina A
docker compose run --rm -T dev dotnet run --project Radar -c Release -- cancelar local
echo "$?"
docker compose run --rm -T dev dotnet run --project Radar -c Release -- cancelar usuario
echo "$?"
docker compose run --rm -T dev dotnet run --project Radar -c Release -- cancelar prazo
echo "$?"
```

Leia primeiro a linha que começa com `usuario=`. Nos dois primeiros comandos deve aparecer `usuario=True prazo=False`. No terceiro, `usuario=False prazo=True`. O primeiro par é igual para `local` e `usuario`. Ele explica **quem pediu** a parada. Para descobrir **até onde ela chegou**, leia a linha de atividade da origem antes da limpeza.

| Modo | O que aparece antes da limpeza | Retorno |
| --- | --- | --- |
| `local` | desistência, ativa 1, canceladas 0 | 21 |
| `usuario` | desistência, ativa 0, canceladas 1 | 0 |
| `prazo` | prazo, ativa 0, canceladas 1 | 0 |

Os três devem terminar com `limpeza ativos=0`. Se você só observar essa última linha, os cenários parecem idênticos. No primeiro, a vaga só voltou porque a bancada abriu o portão de emergência. No segundo e no terceiro, a origem já abandonara a espera antes de qualquer ajuda. O retorno 22 significa que a operação entregou uma resposta normal onde esperávamos observar uma interrupção.

Repare na diferença entre devolver um inteiro e sair do método. O `return` calcula o código com o retrato da origem. O `finally` ainda roda antes da saída. Esse pequeno detalhe permite registrar uma falha e deixar o ambiente limpo ao mesmo tempo.

**Em `m`, substitua**

```bash
  help) echo "ambiente | pacotes | fila | pausa | encontro | paralelo | falhas | dotnet | shell | down" ;;
```

**Por**

```bash
  help) echo "ambiente | pacotes | fila | pausa | encontro | paralelo | falhas | cancelar | dotnet | shell | down" ;;
  cancelar) radar cancelar "$@" ;;
```

```bash
# Máquina A
./m cancelar local
echo "$?"
./m cancelar usuario
echo "$?"
./m cancelar prazo
echo "$?"
```

## Para onde levar o token?

1. Na cópia, troque somente `await limpar.Task.WaitAsync(abortado);` por `await limpar.Task;`. Execute `./m cancelar usuario`. Qual dos dois relógios vai acusar a falha? Restaure e repita.
2. O caixa debitou o cartão e o cliente desistiu antes de receber o comprovante. Decida o que pode ser interrompido e o que precisa terminar. Como evitaria uma segunda cobrança?

### Depois da tentativa

O cliente abandona a espera, mas a rota deixou de observar a conexão. O prazo de proteção de `terminou` vence e aparece `TimeoutException`. O `finally` abre o portão. Essa falha é diferente de 21, pois o cliente tentou propagar o sinal. Após restaurar, confira o contador da origem e a saída zero. Não transforme um timeout do teste em prova de cancelamento bem-sucedido.

No caixa, separe a produção da tela do registro do débito. Registre uma identidade durável para a operação, reconcilie o resultado com o provedor e ofereça uma consulta do recibo. Uma segunda tentativa com a mesma identidade deve recuperar o estado, respeitando o contrato de idempotência do provedor. O processamento que precisa sobreviver à desconexão requer outro responsável e outro prazo.

Se mil clientes desistirem juntos, ainda haverá um intervalo entre pedir a interrupção e receber os recursos de volta. Precisamos de uma forma de controlar quantos entram.

[Voltar ao sumário](Sum%C3%A1rio.md)
