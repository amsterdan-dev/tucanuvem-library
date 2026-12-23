# 9. Só duas consultas por vez

A livraria permite duas cotações em andamento por parceiro. A terceira escola fecha a tela antes de ser atendida. A primeira recebe uma resposta inválida. Quando o movimento acaba, a equipe descobre que só uma vaga pode ser usada.

Faça a conta como se as vagas fossem duas chaves de um armário. Quem recebeu uma chave? Quem entrou apenas na fila? Quem ainda deve devolver alguma coisa quando o processamento falha?

## Limite a operação certa

Um [SemaphoreSlim](https://learn.microsoft.com/en-us/dotnet/api/system.threading.semaphoreslim.waitasync?view=net-10.0) mantém uma contagem de permissões no processo. Com duas livres, as duas primeiras aquisições podem terminar imediatamente. Com zero, uma nova chamada a `WaitAsync` pode aguardar sem prender a thread. Cada `Release` devolve uma permissão ou permite que um interessado avance. O construtor receberá contagem inicial e máxima. Isso ajuda a detectar devoluções em excesso.

Defina a unidade antes de escolher o número. Uma cotação do painel dispara três requisições. Limitar dois **painéis** ainda permitiria até seis leituras. Para proteger um parceiro, coloque a aquisição imediatamente antes do trabalho daquele parceiro e mantenha a vaga até consumir e liberar o recurso correspondente. Se o mesmo fornecedor atende duas réplicas da API, cada réplica com limite dois pode permitir quatro acessos ao todo.

Também há uma diferença entre duas operações em andamento e duas operações por segundo. Se cada leitura durar 10 ms, as vagas podem girar muitas vezes em um segundo. Para um contrato por intervalo, investigue uma janela ou um balde de fichas. Para controlar simultaneidade, vamos acompanhar as vagas.

## Quatro pessoas, duas permissões

Retome o projeto do capítulo 8. Em vez de escolher durações artificiais para as lojas, segure explicitamente os dois primeiros trabalhos. A mesma função poderá envolver uma chamada HTTP ou outra operação assíncrona.

**Arquivo `Radar/Portaria.cs`**

```csharp
sealed class Portaria(int limite) : IDisposable
{
    readonly SemaphoreSlim vagas = new(limite, limite);
    public int Livres => vagas.CurrentCount;

    public async Task Usar(Func<Task> trabalho, CancellationToken ct, bool reter = false)
    {
        await vagas.WaitAsync(ct);
        try
        {
            ct.ThrowIfCancellationRequested();
            await trabalho();
        }
        finally { if (!reter) vagas.Release(); }
    }

    public void Dispose() => vagas.Dispose();

    public static async Task<int> Provar(bool reter)
    {
        using var porta = new Portaria(2);
        var abrir = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        Task primeira = porta.Usar(async () =>
        {
            await abrir.Task;
            throw new InvalidDataException("cotação rejeitada");
        }, CancellationToken.None, reter);
        Task segunda = porta.Usar(() => abrir.Task, CancellationToken.None);

        int passou = 0;
        Task Contar()
        {
            Interlocked.Increment(ref passou);
            return Task.CompletedTask;
        }
        using var saida = new CancellationTokenSource();
        Task terceira = porta.Usar(Contar, saida.Token);
        Task quarta = porta.Usar(Contar, CancellationToken.None);
        bool bloqueadas = !terceira.IsCompleted && !quarta.IsCompleted && porta.Livres == 0;
        saida.Cancel();
        try { await terceira; }
        catch (OperationCanceledException) when (saida.IsCancellationRequested) { }
        Console.WriteLine($"na fila cancelada={terceira.IsCanceled} livres={porta.Livres}");
        abrir.SetResult();
        try { await Task.WhenAll(primeira, segunda, quarta); }
        catch (InvalidDataException e) { Console.WriteLine(e.Message); }
        Console.WriteLine($"executadas da fila={passou} livres={porta.Livres}");
        if (!bloqueadas || !terceira.IsCanceled || !primeira.IsFaulted || passou != 1) return 24;
        return porta.Livres == 2 ? 0 : 23;
    }
}
```

A linha decisiva é `await vagas.WaitAsync(ct)` **antes** do `try`. Se a espera for cancelada, não houve aquisição a compensar. Se passar, até uma exceção no primeiro passo do trabalho deve atravessar a devolução. A opção `reter` existe para simular a perda na primeira chamada. Em código de serviço, remova esse desvio e devolva sempre no `finally`.

A fila avança ao mesmo tempo que alguém pede o cancelamento. Se a espera terminar com sucesso, a vaga já é nossa. Antes de iniciar o trabalho, `ThrowIfCancellationRequested` confere mais uma vez o sinal. Faça essa verificação **dentro** do `try`. Assim, se ela interromper a chamada, o `finally` pode devolver a vaga. A verificação cobre o cancelamento já sinalizado. O trabalho ainda precisa observar cancelamentos posteriores.

O programa usa o mecanismo do capítulo 4. As primeiras aquisições completam de imediato. A execução das duas primeiras chamadas chega até o portão ainda fechado. Quando criamos as outras, o semáforo já está vazio. Não precisamos dormir para supor que a fila se formou.

| Instante | Livres | Quem pode usar o recurso |
| --- | --- | --- |
| Entrada da primeira e da segunda | 0 | As duas que aguardam o portão |
| Cancelamento da terceira | 0 | As mesmas duas |
| Liberação do portão | Variável | A quarta pode começar assim que conseguir uma vaga |
| Todas as tarefas observadas | 2 se tudo voltou | Ninguém permanece dentro |

`CurrentCount` é um retrato que pode mudar logo após a leitura. O teste o consulta em marcos controlados. Em produção, consultar se é positivo e só depois decidir entrar permitiria a outra chamada consumir a vaga nesse intervalo. Para tentar adquirir sem aguardar, use a operação de aquisição com prazo zero.

A quarta chamada apenas incrementa um contador. Queremos provar que foi atendida uma vez. Se as duas últimas fossem elegíveis, não deveríamos presumir ordem estrita de chegada com esse semáforo. Uma política comercial de atendimento por ordem exige uma fila que materialize essa regra.

**Em `Radar/Program.cs`, substitua**

```csharp
Console.Error.WriteLine("Uso: ambiente [esperado] | pacotes n | fila | pausa pronta|pendente | encontro fila|juntas | paralelo n grau | falhas primeira|todas | cancelar local|usuario|prazo");
```

**Por**

```csharp
if (args is ["limite", "reter" or "liberar"])
    return await Portaria.Provar(args[1] == "reter");

Console.Error.WriteLine("Uso: ambiente [esperado] | pacotes n | fila | pausa pronta|pendente | encontro fila|juntas | paralelo n grau | falhas primeira|todas | cancelar local|usuario|prazo | limite reter|liberar");
```

## Faça o defeito aparecer depois da última resposta

```bash
# Máquina A
docker compose run --rm -T dev dotnet run --project Radar -c Release -- limite reter
echo "$?"
docker compose run --rm -T dev dotnet run --project Radar -c Release -- limite liberar
echo "$?"
```

Em ambos os casos, espere `na fila cancelada=True livres=0` e `cotação rejeitada`. A primeira chamada falha de propósito. A quarta é executada uma vez nos dois modos. Só o inventário final separa os resultados.

- Em `reter`, a primeira vaga some. `executadas da fila=1 livres=1` produz 23.
- Em `liberar`, as duas voltam. `executadas da fila=1 livres=2` produz 0.
- O código 24 indica que o próprio cenário falhou. Confira o cancelamento, a formação da fila, a falha da primeira ou o contador da quarta.

**Em `m`, substitua**

```bash
  help) echo "ambiente | pacotes | fila | pausa | encontro | paralelo | falhas | cancelar | dotnet | shell | down" ;;
```

**Por**

```bash
  help) echo "ambiente | pacotes | fila | pausa | encontro | paralelo | falhas | cancelar | limite | dotnet | shell | down" ;;
  limite) radar limite "$@" ;;
```

```bash
# Máquina A
./m limite reter
echo "$?"
./m limite liberar
echo "$?"
```

Esse é um defeito que pode escapar de testes que só examinam a resposta atual. A próxima dupla de escolas encontraria um limite efetivo menor. Após mais uma perda, nenhuma operação conseguiria entrar. Um prazo limita a espera individual, mas não restaura a capacidade perdida.

## A fila também custa memória

1. A equipe cria uma nova `Portaria(2)` a cada chamada do fornecedor. O que acontece com dez chamadas simultâneas?
2. Um importador recebe 200 mil itens. Todos usam o mesmo semáforo de dois lugares. A memória continua crescendo. Desenhe onde ficam os itens ainda fora do trecho protegido e indique como pressionaria o produtor a desacelerar.

### Depois da tentativa

Dez portarias independentes permitem que os dez pedidos entrem. A vida útil do limitador deve acompanhar o orçamento protegido. Compartilhe um por parceiro dentro da unidade escolhida e descarte-o só depois que os usuários terminarem.

Uma coleção materializada de tarefas pode conservar argumentos, buffers e continuações enquanto espera. A contagem dois limita só os que entraram. Um leitor incremental que aguarde espaço antes de publicar o próximo item consegue limitar trabalho pendente. Voltaremos a essa ideia com canais. Antes disso precisamos proteger um tipo diferente de vaga, aquela que deixa de existir quando alguém a reserva.

## Quem pode devolver a chave?

A primeira escola cancelou a espera no próprio terminal. A segunda ainda tem uma cotação em andamento. A terceira quer entrar. O terminal da primeira mostrar “cancelado” basta para prometer à loja um máximo de duas consultas simultâneas?

**Resposta comentada.** Se a primeira consulta continuar ativa na loja, admitir a terceira produzirá três operações lá. Desenhe separadamente as vagas do cliente e as operações que a loja iniciou e concluiu. Um limite local protege o recurso local. Se a promessa for sobre a loja inteira, precisamos de uma forma de controlar admissões também onde o trabalho acontece.

[Voltar ao sumário](Sum%C3%A1rio.md)
