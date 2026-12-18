# 4. O que acontece no await?

O balcão Sul oferece um cupom de R$ 1,00. Quando a cotação vem da rede, o painel registra que voltou da chamada antes de calcular o desconto. Quando o valor já está no cache, o desconto aparece primeiro. A equipe encontrou uma corrida? Ou os dois comportamentos cabem no mesmo método, sem nenhum defeito?

Faça uma previsão em duas colunas. Na primeira, o preço só ficará disponível depois que você deixar. Na segunda, o preço já estará pronto na primeira linha da operação. Em qual coluna o chamador recupera o controle antes da subtração?

## Separe a tarefa, a thread e a operação

Uma operação tem uma história, como obter um preço, validá-lo e entregá-lo. Uma `Task<int>` representa a conclusão futura ou já ocorrida de um trabalho que produz um inteiro se for bem-sucedido. Também pode terminar com falha ou cancelamento. A thread executa instruções. Não há uma correspondência de uma thread exclusiva para cada tarefa.

No capítulo anterior, a loja simulada esperou com `Task.Delay`. O temporizador pode permanecer pendente sem dedicar uma thread à contagem regressiva. Quando vencer, haverá trabalho para executar a continuação. No capítulo 2, `Thread.Sleep` reteve a thread que fez a chamada, embora ela consumisse pouca CPU. As duas opções conseguem produzir uma pausa de 250 ms para o observador. O custo para um servidor que atende outras pessoas é diferente.

O [.NET reutiliza threads em um pool](https://learn.microsoft.com/en-us/dotnet/standard/threading/the-managed-thread-pool). Imagine uma fila de dez atendimentos que precisam de dois pequenos trechos de CPU separados por uma longa espera. Reter uma thread durante cada espera exige trabalhadores disponíveis para atender os demais. Liberar o trabalhador permite que ele execute outros trechos prontos. Isso não abrevia a resposta de uma loja lenta. E todo código executado antes da primeira suspensão continua custando tempo a quem chama.

## Percorra um await com lápis

Leia `int recebido = await preco;` como uma bifurcação. O [operador await](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/operators/await) consulta o estado da operação.

| Estado encontrado | O que faz o método | O que o chamador pode observar |
| --- | --- | --- |
| Já concluída com sucesso | Obtém o preço e segue imediatamente | Pode receber a tarefa de desconto já concluída |
| Ainda pendente | Guarda o ponto de retorno e organiza a continuação | Pode receber uma tarefa de desconto ainda pendente |
| Concluída com falha | Ao obter o resultado, observa uma exceção | Se a exceção escapar do método assíncrono, a tarefa devolvida por ele registra a falha |

Uma continuação é o trabalho que falta depois da espera. O compilador transforma o método em uma máquina de estados capaz de preservar valores necessários entre esses trechos. A ideia é guardar a etapa e os dados para retomá-la. A [análise de Stephen Toub sobre async e await](https://devblogs.microsoft.com/dotnet/how-async-await-really-works/) mostra a transformação em detalhe. Na próxima leitura do código, marque o que precisa sobreviver à pausa. A lista de eventos, por exemplo, ainda será usada.

O método assíncrono começa a executar no caminho de quem o chamou. O modificador `async` permite a transformação. Ele não agenda por si só a execução em outra thread. Se uma consulta de cache devolver uma tarefa pronta, passar por um `await` pode não produzir suspensão alguma. Contar palavras `await` no arquivo seria uma forma ruim de estimar trocas de thread.

## Construa um fornecedor cujo relógio você controla

Uma rede rápida demais tornaria o resultado difícil de reproduzir. Usaremos uma [TaskCompletionSource](https://learn.microsoft.com/en-us/dotnet/api/system.threading.tasks.taskcompletionsource-1?view=net-10.0). Quem possui a fonte decide quando concluí-la. Quem recebe só a propriedade `Task` pode esperar e observar. Essa separação também é útil para adaptar um evento de uma biblioteca antiga. Uma API que já devolve uma tarefa costuma dispensar essa ponte.

Retome a pasta do capítulo 3. A experiência ocupa um arquivo isolado. Ela permite observar o mecanismo antes de aplicá-lo às três lojas.

**Arquivo `Radar/Pausa.cs`**

```csharp
static class Pausa
{
    static async Task<int> Descontar(Task<int> preco, List<string> trilha)
    {
        trilha.Add("entrei");
        int recebido = await preco;
        trilha.Add("retomei");
        return recebido - 100;
    }

    public static async Task<int> Observar(bool pronta)
    {
        var trilha = new List<string> { "chamei" };
        var origem = new TaskCompletionSource<int>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        if (pronta) origem.SetResult(4000);

        Task<int> desconto = Descontar(origem.Task, trilha);
        trilha.Add("voltei");
        bool terminouNaChamada = desconto.IsCompleted;
        if (!pronta)
        {
            trilha.Add("vou liberar");
            origem.SetResult(4000);
        }
        int valor = await desconto;
        trilha.Add("usei");

        string observado = string.Join(" > ", trilha);
        Console.WriteLine(observado);
        Console.WriteLine($"pronta ao voltar={terminouNaChamada} total={valor}");
        string esperado = pronta
            ? "chamei > entrei > retomei > voltei > usei"
            : "chamei > entrei > voltei > vou liberar > retomei > usei";
        return observado == esperado && terminouNaChamada == pronta && valor == 3900 ? 0 : 16;
    }
}
```

Há duas tarefas. `origem.Task` entrega 4.000 centavos. `desconto` representa a conclusão de `Descontar`, que produz 3.900. O teste consulta `IsCompleted` uma vez ao voltar da chamada. Em programas comuns uma tarefa pode terminar um instante depois dessa leitura. Aqui a condição é controlada. No caso pendente, o único produtor ainda não recebeu a oportunidade de chamar `SetResult`.

[RunContinuationsAsynchronously](https://learn.microsoft.com/en-us/dotnet/api/system.threading.tasks.taskcreationoptions?view=net-10.0) evita executar diretamente, dentro da conclusão da fonte, as continuações já registradas nela. Essa opção ajuda a separar a execução do produtor da do consumidor. Um consumidor que encontra a tarefa pronta pode continuar imediatamente, sem registrar uma continuação. Uma continuação agendada também pode começar em outro trabalhador antes que o produtor execute sua linha seguinte.

Por que uma `List<string>` comum basta aqui? No caminho pendente, o produtor escreve “vou liberar” **antes** de entregar o preço. Depois, só escreve “usei” ao concluir a espera por `desconto`. No meio, quem acrescenta “retomei” é o consumidor. No caminho pronto, tudo acontece em sequência. Não há duas escritas simultâneas previstas. Se acrescentássemos uma escrita logo após `SetResult` e antes de aguardar o desconto, teríamos de rever essa garantia. É por isso que registrar a execução também exige um projeto cuidadoso.

**Em `Radar/Program.cs`, substitua**

```csharp
Console.Error.WriteLine("Uso: ambiente [esperado] | pacotes n | fila");
```

**Por**

```csharp
if (args is ["pausa", "pronta" or "pendente"])
    return await Pausa.Observar(args[1] == "pronta");

Console.Error.WriteLine("Uso: ambiente [esperado] | pacotes n | fila | pausa pronta|pendente");
```

```bash
# Máquina A
docker compose run --rm -T dev dotnet run --project Radar -c Release -- pausa pendente
echo "$?"
docker compose run --rm -T dev dotnet run --project Radar -c Release -- pausa pronta
echo "$?"
```

Espere zero nos dois casos. Compare as duas posições da palavra “retomei”.

```text
chamei > entrei > voltei > vou liberar > retomei > usei
pronta ao voltar=False total=3900

chamei > entrei > retomei > voltei > usei
pronta ao voltar=True total=3900
```

No caso pronto, “retomei” quer dizer apenas que alcançamos o trecho após o `await`. O rótulo não prova uma pausa. A presença de “voltei” depois dele mostra que o cálculo terminou antes de o chamador prosseguir. No caso pendente, o próprio chamador precisa recuperar o controle para abrir o portão. Trocar a chamada por `Descontar(...).Result` o bloquearia antes de chegar a `SetResult`. Nessa versão ninguém mais produziria o valor necessário. Reconheça a dependência circular no papel e mantenha o programa executável.

**Em `m`, substitua**

```bash
  help) echo "ambiente | pacotes | fila | dotnet | shell | down" ;;
```

**Por**

```bash
  help) echo "ambiente | pacotes | fila | pausa | dotnet | shell | down" ;;
  pausa) radar pausa "$@" ;;
```

```bash
# Máquina A
./m pausa pronta
./m pausa pendente
./m fila
```

Agora volte ao `foreach` da cotação. O método `EmFila` pode devolver uma tarefa ao próprio chamador enquanto Norte trabalha. A continuação que inicia Sul continua depois do `await` de Norte. Devolver o controle para uma camada superior e iniciar a próxima iteração são acontecimentos distintos.

## O defeito que o total ocultou

Na cópia, substitua `int recebido = await preco;` por `int recebido = await Task.FromResult(4000);`. Isso simula uma otimização defeituosa que sempre usa o valor de um teste anterior. Rode o modo `pausa pendente`. Verifique o total, a posição de “voltei” e o código. Restaure a linha e repita os dois modos.

A quantia continua correta por coincidência. A antecipação de “retomei” e `pronta ao voltar=True` quebram o contrato do modo pendente. A saída é 16. Só conferir o preço aprovaria o código que ignorou o fornecedor. Por outro lado, seria errado impor suspensão a um cache cujo contrato permite devolver valores prontos. A exigência deste teste decorre do fornecedor que deliberadamente só responde depois do sinal.

## O que precisa acontecer antes de começar?

1. Um desenvolvedor quer ligar o indicador de progresso depois de chamar o método de consulta. Dentro do método, o indicador é desligado assim que os dados chegam. Desenhe as duas ordens possíveis.
2. Uma exportação primeiro calcula todos os pacotes do capítulo 2 e só então usa `await` para enviar o resultado. Chamar o método assíncrono já mantém a tela responsiva?

### Depois da tentativa

Se o preço vier pronto, a rotina pode desligar o indicador antes que o chamador o ligue. A tela termina ocupada para sempre. Prefira um único responsável que ligue antes de iniciar, aguarde a operação e desligue no `finally`. Se uma consulta puder substituir outra, o término antigo não deve desligar o indicador da nova. Acrescente a identidade da pesquisa ao teste.

O cálculo pesado anterior à suspensão continua no caminho da chamada. Em uma interface, pode haver motivo para transferir trabalho de CPU a outro trabalhador. Em um servidor, empacotar cada cálculo em `Task.Run` também usa recursos do processo. Primeiro separe a parte que depende de CPU da que aguarda I/O, como orientam os [cenários de programação assíncrona](https://learn.microsoft.com/en-us/dotnet/csharp/asynchronous-programming/async-scenarios). A próxima experiência começa pelas três leituras independentes.

[Voltar ao sumário](Sum%C3%A1rio.md)
