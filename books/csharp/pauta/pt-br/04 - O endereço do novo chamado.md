# 4. O endereço do novo chamado

A impressora do estoque parou. O computador da recepção também. A atendente abre dois chamados, recebe duas confirmações e anota o mesmo endereço nas duas fichas. Até aqui, toda a nossa API cabe em `/chamados/42`.

**Antes de programar**, escolha quem deve decidir o endereço de um novo chamado. Se cada cliente usar “o maior número que vi mais um”, como dois balcões trabalhando ao mesmo tempo evitariam escolher o mesmo número?

Vamos fazer o servidor atribuir a identidade e devolver um endereço que qualquer um dos dois balcões possa consultar. A prova será abrir esse endereço sem adivinhar o número.

## Escolha o que pode ser escrito

O recurso é o chamado. JSON é uma representação dele. Uma coleção de chamados também é um recurso. Vamos expor a coleção em `/chamados` e cada elemento em `/chamados/{id}`. São endereços HTTP. A organização dos arquivos e o nome da tabela ainda podem mudar.

| Pedido | Intenção | Resultado esperado agora |
| --- | --- | --- |
| `POST /chamados` | Incluir um item cujo ID ainda não conheço | `201 Created`, endereço e representação |
| `GET /chamados/42` | Obter a representação atual | `200` ou `404` |
| `PUT /chamados/42` | Substituir os campos editáveis desse item | `204` ou `404` |

O HTTP também permite usar PUT para criar em um endereço conhecido. Neste contrato, só o servidor escolhe identificadores e o PUT exige um chamado existente. Essa distinção evita que um erro de digitação abra um segundo chamado. Leia as regras de [POST](https://www.rfc-editor.org/rfc/rfc9110.html#section-9.3.3) e [PUT](https://www.rfc-editor.org/rfc/rfc9110.html#section-9.3.4) com esse exemplo em mente.

Pare a API anterior com Ctrl+C. Crie o tipo de entrada e o de saída. `Edit` é o DTO, o objeto usado para transportar os dados que o cliente pode alterar. `Ticket` inclui a identidade. Vamos retirar a declaração antiga do final de `Program.cs` ao substituir o arquivo mais adiante. Faça o build depois das quatro mudanças.

**Arquivo `src/Pauta.Api/Ticket.cs`**

```csharp
record Edit(string Title, string Priority);
record Ticket(int Id, string Title, string Priority);
```

## Defina uma operação indivisível

Imagine duas threads executando `++lastId` fora de um bloqueio. Ler, somar e escrever não formam uma operação indivisível. Mesmo um contador atômico deixaria em aberto quem protege o dicionário. Por enquanto, use uma única seção crítica para a alocação e a inclusão. Uma instância de `TicketStore` atende todos os pedidos deste processo.

**Arquivo `src/Pauta.Api/TicketStore.cs`**

```csharp
sealed class TicketStore
{
    private readonly object gate = new();
    private int lastId = 42;
    private readonly Dictionary<int, Ticket> tickets = new()
    {
        [42] = new(42, "Erro ao imprmir", "normal")
    };

    public Ticket? Find(int id)
    {
        lock (gate)
            return tickets.GetValueOrDefault(id);
    }

    public Ticket Create(Edit edit)
    {
        lock (gate)
        {
            var item = new Ticket(++lastId, edit.Title, edit.Priority);
            tickets.Add(item.Id, item);
            return item;
        }
    }

    public bool Replace(int id, Edit edit)
    {
        lock (gate)
        {
            if (!tickets.ContainsKey(id)) return false;
            tickets[id] = new(id, edit.Title, edit.Priority);
            return true;
        }
    }
}
```

A chave 42 mantém a história da primeira parte. Guardamos os números em `int` e não reciclamos chaves. O primeiro POST em um processo novo cria o 43. O cliente deve funcionar mesmo se outro pedido chegar antes e consumir esse número.

`Find` pode devolver ausência. `Replace` separa “consegui substituir” de “não havia esse ID”. No caminho de atualização usamos o ID da rota. Uma propriedade recebida no JSON não pode mudar a chave do dicionário.

## Reúna rotas que pertencem ao mesmo recurso

**Arquivo `src/Pauta.Api/Routes.cs`**

```csharp
static class Routes
{
    public static void MapTickets(this WebApplication app)
    {
        var group = app.MapGroup("/chamados");
        group.MapGet("/{id:int}", (int id, TicketStore db) =>
            db.Find(id) is { } ticket ? Results.Ok(ticket) : Results.NotFound());

        group.MapPost("/", (Edit edit, TicketStore db) =>
        {
            var saved = db.Create(edit);
            return TypedResults.Created($"/chamados/{saved.Id}", saved);
        });

        group.MapPut("/{id:int}", (int id, Edit edit, TicketStore db) =>
            db.Replace(id, edit) ? Results.NoContent() : Results.NotFound());
    }
}
```

O método de extensão recebe a aplicação e organiza o prefixo uma vez. `{id:int}` é uma restrição de roteamento. Se `abc` não casar, o GET do item sequer é selecionado. O inteiro 9999 casa e pode levar a uma busca sem resultado. Na tela, os dois casos podem virar `404`. A diferença será importante no capítulo 6.

`TypedResults.Created` produz uma resposta tipada com corpo e `Location`. O endereço começa com uma barra e se resolve a partir da origem. Nosso laboratório atende na raiz. Se o serviço ganhar um prefixo em um gateway, considere uma rota nomeada e geração de links que leve em conta a base da requisição.

Substitua agora o programa. Retire os leitores transitórios e as pistas temporárias do experimento de escopos. O middleware que devolve `X-Pauta-Id` continua útil.

**Arquivo `src/Pauta.Api/Program.cs`**

```csharp
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton<TicketStore>();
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

app.MapTickets();
app.Run();
```

## Siga o endereço recebido

Se a bancada estiver parada, rode `./m up`. Na máquina em A, use `./m build` e `./m run`. Em B, abra `./m shell`. Use essas mesmas janelas nos capítulos seguintes. Ao substituir arquivos, pare A, salve tudo e reinicie. As variáveis de B continuam existindo, mas um processo novo da API em memória perde os chamados criados.

```bash
# dev B
base=http://127.0.0.1:5094
novo='{"title":"Impressora do estoque","priority":"normal"}'
curl -i "$base/chamados" --json "$novo"
```

`--json` já escolhe POST quando você não especifica outro método. Procure `201 Created`, `Location` e `id`. O endereço identifica o recurso criado. Uma resposta 201 não instrui o cliente a fazer um redirecionamento automático.

Abra um segundo chamado. Vamos gravar os cabeçalhos e o corpo em arquivos diferentes porque cada um responde a uma pergunta.

```bash
# dev B
pasta=$(mktemp -d)
curl -fsS -D "$pasta/cab" -o "$pasta/item" "$base/chamados" \
  --json '{"title":"Computador da recepção","priority":"urgente"}'
cat "$pasta/cab"
jq . "$pasta/item"
localizacao=$(awk 'tolower($1)=="location:" {sub(/\r$/, "", $2); print $2}' "$pasta/cab")
curl -i "$base$localizacao"
```

`mktemp -d` cria uma pasta temporária. `-f` faz o cliente falhar diante de um status de erro, `-D` separa os cabeçalhos e `-o` escolhe onde guardar o corpo. A expressão do `awk` encontra o campo sem depender de maiúsculas e retira o retorno de carro do fim da linha HTTP. A concatenação usa o formato de caminho que combinamos para este servidor.

O título devolvido no GET deve ser o da recepção. Troque a prioridade nesse endereço e observe onde o servidor buscou a identidade.

```bash
# dev B
curl -i -X PUT "$base$localizacao" \
  --json '{"title":"Computador da recepção","priority":"normal"}'
curl -sS "$base$localizacao" | jq .
curl -i "$base/chamados/abc"
curl -i "$base/chamados/9999"
```

## Exercício · Duas fichas iguais

Envie o mesmo `novo` duas vezes pelo POST. Compare os dois `Location`. Depois repita o PUT da recepção. Quantos chamados existem a mais?

**Resposta comentada.** Os POSTs criam dois itens. O PUT mantém a identidade e reaplicar o mesmo corpo deixa os campos com o mesmo valor. A igualdade de títulos não prova que dois incidentes são o mesmo. Uma tentativa automática do cliente depois de perder a resposta é um problema diferente, que voltará no capítulo 13.

Antes de seguir, tente enviar prioridade `"ontem"`. A API aceita. A estrutura do JSON não basta para dizer que um pedido faz sentido.

**A seguir** · [O corpo que a API recusou](05%20-%20O%20corpo%20que%20a%20API%20recusou.md)
