# 3. Por que dois serviços receberam estados diferentes?

Um colega tirou a variável `ticket` do programa principal e criou uma classe para guardar chamados. A API continua respondendo `204`, mas a edição desaparece na primeira consulta, mesmo quando Bruno está de férias. Onde você procuraria o erro?

Vamos mudar uma única linha de registro e reproduzir esse defeito. Depois teremos duas explicações para uma edição que desaparece. A última leitura de Ana, feita antes de Bruno salvar, será a pista que separa os casos.

## Quem precisa compartilhar o quê?

Há três necessidades diferentes na nossa API.

| Dado | Por quanto tempo ele precisa existir? | Registro que vamos experimentar |
| --- | --- | --- |
| Chamado em memória | Enquanto esta instância da aplicação viver | `AddSingleton` |
| Identificador de diagnóstico de uma requisição | Enquanto a requisição estiver em andamento | `AddScoped` |
| Objeto leve que consulta o chamado | Uma nova instância a cada resolução neste experimento | `AddTransient` |

Na injeção de dependências, uma classe declara no construtor o que precisa para trabalhar. A aplicação registra como fornecer esses objetos. O container de serviços do .NET cria as instâncias e decide quando reaproveitá-las. Esse uso da palavra *container* designa o mecanismo que monta os objetos C# dentro do processo. O Docker continua responsável pelo ambiente onde o processo roda.

Pare a API anterior. Vamos primeiro dar um dono ao dado que precisa durar entre os pedidos.

**Arquivo `src/Pauta.Api/TicketStore.cs`**

```csharp
sealed class TicketStore
{
    private readonly object gate = new();
    private Ticket current = new("Erro ao imprmir", "normal");

    public Ticket Read()
    {
        lock (gate)
            return current;
    }

    public void Replace(Ticket edit)
    {
        lock (gate)
            current = edit;
    }
}
```

`gate` é um objeto privado que serve de ponto de sincronização. Quem entra em `lock (gate)` espera se outra thread estiver executando um trecho protegido pelo mesmo objeto. Mantemos a seção curta. Ler devolve uma referência a um registro com dois textos. Gravar troca o registro inteiro. Como os campos permanecem imutáveis, uma leitura já entregue não muda quando chega a próxima gravação. Se houvesse uma lista mutável compartilhada dentro do registro, precisaríamos rever essa garantia.

## Faça os objetos deixarem pistas

Substitua o programa. Há três registros antes de `Build`. Na rota GET, pedimos duas vezes o mesmo tipo de leitor para observar a criação de instâncias. Essa duplicação e os cabeçalhos extras servem exclusivamente para o laboratório.

**Arquivo `src/Pauta.Api/Program.cs`**

```csharp
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton<TicketStore>();
builder.Services.AddScoped<RequestStamp>();
builder.Services.AddTransient<TicketReader>();
var app = builder.Build();

app.UseRouting();

app.Use(async (context, next) =>
{
    var request = context.Request;
    var route = (context.GetEndpoint() as RouteEndpoint)?.RoutePattern.RawText;
    var id = context.TraceIdentifier;
    context.Response.Headers["X-Pauta-Id"] = id;
    app.Logger.LogInformation("Entrada {Id} {Method} rota {Route}",
        id, request.Method, route ?? "sem rota");

    await next(context);

    app.Logger.LogInformation("Saída {Id} HTTP {Status}",
        id, context.Response.StatusCode);
});

app.MapGet("/chamados/42", (HttpResponse response, RequestStamp stamp,
    TicketReader first, TicketReader second) =>
{
    response.Headers["X-Escopo"] = stamp.Id;
    response.Headers["X-Escopo-Leitor"] = first.StampId;
    response.Headers["X-Leitores"] = $"{first.Id},{second.Id}";
    return TypedResults.Ok(first.Read());
});

app.MapPut("/chamados/42", (Ticket edit, TicketStore store) =>
{
    store.Replace(edit);
    return TypedResults.NoContent();
});

app.Run();

record Ticket(string Title, string Priority);

sealed class RequestStamp(ILogger<RequestStamp> logger) : IDisposable
{
    public string Id { get; } = Guid.NewGuid().ToString("N");
    public void Dispose() => logger.LogInformation("Fim do escopo {Stamp}", Id);
}

sealed class TicketReader(TicketStore store, RequestStamp stamp)
{
    public string Id { get; } = Guid.NewGuid().ToString("N");
    public string StampId => stamp.Id;
    public Ticket Read() => store.Read();
}
```

Comece por `TicketReader`. Seu construtor recebe `TicketStore` e `RequestStamp`. O próprio leitor gera um ID. Já `StampId` retorna o ID de uma dependência. Podemos comparar esse valor com o do `RequestStamp` que o endpoint recebeu diretamente. O resolvedor conhece esses tipos porque os registramos antes de montar a aplicação.

Na escrita, a assinatura combina dois mundos. `Ticket edit` vem do JSON enviado pelo cliente, enquanto `TicketStore store` vem dos serviços registrados. O cliente controla os valores da edição. A aplicação mantém a responsabilidade de encontrar o objeto que guarda os dados.

## Conte as instâncias antes de contar os pedidos

Use `./m run` na máquina e abra outra sessão com `./m shell`. Agora preveja quantos IDs de escopo e de leitor diferentes aparecerão em dois pedidos.

```bash
# dev B
url=http://127.0.0.1:5094/chamados/42
curl -i "$url"
curl -i "$url"
```

1. Compare `X-Escopo` com `X-Escopo-Leitor` na primeira resposta. São iguais. Os dois caminhos chegaram ao mesmo serviço no escopo da requisição.
2. Compare os dois valores separados por vírgula em `X-Leitores`. São diferentes. Cada parâmetro `TicketReader` recebeu uma nova instância.
3. Compare `X-Escopo` entre as duas respostas. O segundo pedido recebeu outro identificador. O escopo pertence ao pedido, mesmo que um cliente reutilize sua conexão.
4. Procure em A a mensagem `Fim do escopo` com o ID da primeira resposta. O framework chama `Dispose` quando termina o escopo. A classe que recebeu o serviço emprestado não precisa descartá-lo por conta própria.

A previsão completa era de dois identificadores de escopo e quatro de leitor. `X-Pauta-Id` continua identificando cada requisição como no capítulo 2. Criamos as outras pistas para enxergar o caminho da resolução de dependências.

## Faça a edição desaparecer sem um segundo autor

Antes da mudança, confirme que o servidor guarda uma edição quando existe só um autor.

```bash
# dev B
ana='{"title":"Erro ao imprmir","priority":"urgente"}'
curl -i -X PUT "$url" --json "$ana"
curl -sS "$url" | jq -r .priority
```

O `-r` imprime a string sem as aspas do JSON. Espere `urgente`. Pare A, troque apenas `builder.Services.AddSingleton<TicketStore>();` por `builder.Services.AddScoped<TicketStore>();` e reinicie a API. Faça de novo **a escrita e a leitura**, nessa ordem. O reinício por si só já reinicializa a memória. Por isso o PUT deve acontecer depois de reiniciar.

O resultado agora é `204` seguido de `normal`. O pedido de escrita recebeu um armazenamento, gravou nele e terminou. A leitura começou em outro escopo, com um novo armazenamento e o chamado inicial. O problema está no tempo de vida do objeto que contém o dado. Restaure `AddSingleton<TicketStore>()` e reinicie a API.

**Limite da decisão.** Um singleton é compartilhado por quem usa aquele provedor de serviços. Se a aplicação iniciar em dois processos, cada um terá seu próprio armazenamento e seu próprio `gate`. Além disso, o próprio serviço precisa ser seguro para uso concorrente. Manter uma dependência scoped em um singleton prenderia um objeto de vida curta além de seu escopo. O desenho atual tem a direção inversa. Um leitor transitório usa um armazenamento compartilhado e o identificador do pedido atual.

### Acompanhe uma edição de código

Pare o servidor e use `./m watch`. Faça um GET para que o armazenamento exista. No inicializador de `current` em `TicketStore.cs`, mude o título para `Erro de impressão`. Se o monitor informar que aplicou a mudança sem reiniciar, faça outro GET. Qual título aparece?

O inicializador já rodou quando o serviço foi criado. Atualizar o código não obriga o host a construir outro singleton. Depois de um reinício completo e de uma nova leitura, o título novo aparece. Se o monitor tiver precisado reiniciar o processo, essa segunda situação já ocorreu. Restaure o texto com o erro original e reinicie. O defeito de digitação tem um papel no próximo ensaio.

## Exercício · O bloqueio resolveu o problema de Ana?

Com o registro singleton restaurado, repita o PUT de Ana. Leia a prioridade. Envie o corpo que Bruno preparou antes da mudança e leia outra vez.

```bash
# dev B
curl -i -X PUT "$url" --json "$ana"
curl -sS "$url" | jq -r .priority
bruno='{"title":"Erro ao imprimir","priority":"normal"}'
curl -i -X PUT "$url" --json "$bruno"
curl -sS "$url" | jq -r .priority
```

**Resposta comentada.** A primeira leitura dá `urgente`. A segunda dá `normal`. Agora o armazenamento é o mesmo. O bloqueio organiza as duas gravações, mas o segundo pedido ainda pode ter sido preparado sobre uma cópia antiga. Para superar essa limitação vamos comparar a versão conhecida pelo cliente com a versão atual dentro do mesmo trecho que grava.

No próximo capítulo o chamado ganhará um endereço próprio. Para rever os mecanismos deste capítulo, consulte os [tempos de vida dos serviços](https://learn.microsoft.com/en-us/dotnet/core/extensions/dependency-injection/service-lifetimes), as [diretrizes de descarte de dependências](https://learn.microsoft.com/en-us/dotnet/core/extensions/dependency-injection/guidelines) e a [instrução lock](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/statements/lock).

## Uma mudança de cada vez

Qual seria o menor ensaio capaz de separar uma loja de dados que esquece tudo de um salvamento que usa informação antiga?

**Resposta comentada.** Faça uma única edição e leia por uma nova requisição antes de permitir a edição de Bruno. Se a alteração já desapareceu, investigue onde cada pedido obtém o estado. Se sobreviveu, só então repita o salvamento a partir da cópia antiga. As duas falhas têm o mesmo sintoma na última tela.

**A seguir** · [O endereço do novo chamado](04%20-%20O%20endere%C3%A7o%20do%20novo%20chamado.md)
