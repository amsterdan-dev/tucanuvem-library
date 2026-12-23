# 9B. Empréstimos, concorrência em memória e contrato HTTP

## Mapa do capítulo

- Permitir que o cadastro e a retirada consultem os mesmos exemplares em memória.
- Observar duas tentativas de retirada e identificar onde o lock protege a regra.
- Retirar os endpoints de `Program.cs` e conferir o HTTP de ponta a ponta.

## Do catálogo ao empréstimo

No capítulo 9A, a criação já ficou separada da API e do armazenamento. Vamos manter `CatalogUseCases.cs` e acrescentar Empréstimos. O catálogo decide como registrar e encontrar exemplares. Empréstimos decide como criar e devolver uma retirada. Quem atende ao empréstimo precisa de duas respostas na hora da gravação. O exemplar existe? Ainda está disponível? Vamos escrever essa obrigação numa interface. Chamamos essa interface de porta (`port`) porque ela define o que o código pode pedir sem escolher como guardar as retiradas.

A tabela é o contrato que vamos preservar durante a troca de armazenamento. O prefixo é `/books` para exemplares e `/loans` para empréstimos.

| Operação | Sucesso | Respostas previstas |
| --- | --- | --- |
| `GET /books?offset=0&limit=20` | 200 com um array | 400 para limites inválidos |
| `POST /books` | 201 com o exemplar e `Location` | 400 para título vazio, longo ou com caractere nulo |
| `GET /books/{id}` | 200 | 404 |
| `POST /books/{id}/loans` | 201 com recibo e `Location` | 400, 404, 409 |
| `GET /loans/{id}` | 200 com recibo | 404 |
| `PUT /loans/{id}/return` | 204, inclusive em repetição | 404 se ausente, 409 se o relógio anteceder uma retirada ativa |

**Arquivo `src/Circula.Application/Circulation/CirculationUseCases.cs`**

```csharp
using Circula.Domain.Circulation;

namespace Circula.Application.Circulation;

public sealed record LoanReceipt(Guid Id, Guid BookId, DateTimeOffset BorrowedAt, DateTimeOffset? ReturnedAt)
{
    public static LoanReceipt From(Loan loan) =>
        new(loan.Id, loan.BookId, loan.BorrowedAt, loan.ReturnedAt);
}

public enum BorrowStatus { Created, MissingBook, AlreadyBorrowed, InvalidMemberCode, InvalidClock }
public sealed record BorrowResult(BorrowStatus Status, LoanReceipt? Receipt = null);
public enum ReturnStatus { Returned, MissingLoan, InvalidClock }

public interface ILoanStore
{
    Task<LoanReceipt?> FindAsync(Guid id, CancellationToken ct);
    Task<BorrowResult> TryBorrowAsync(Loan loan, CancellationToken ct);
    Task<ReturnStatus> ReturnAsync(Guid loanId, DateTimeOffset now, CancellationToken ct);
}

public sealed class CirculationUseCases(ILoanStore store, TimeProvider clock)
{
    public Task<LoanReceipt?> FindAsync(Guid id, CancellationToken ct) => store.FindAsync(id, ct);

    public Task<BorrowResult> BorrowAsync(Guid bookId, string? input, CancellationToken ct)
    {
        var code = input?.Trim();
        if (code is null || code.Length is < 1 or > 30 ||
            !code.All(character => char.IsAsciiLetterOrDigit(character) || character == '-'))
        {
            return Task.FromResult(new BorrowResult(BorrowStatus.InvalidMemberCode));
        }

        var loan = new Loan(Guid.NewGuid(), bookId, code, GetCurrentTime());
        return store.TryBorrowAsync(loan, ct);
    }

    public Task<ReturnStatus> ReturnAsync(Guid id, CancellationToken ct) =>
        store.ReturnAsync(id, GetCurrentTime(), ct);

    private DateTimeOffset GetCurrentTime()
    {
        var utc = clock.GetUtcNow();
        return utc.AddTicks(-(utc.Ticks % 10));
    }
}
```

## O que acontece numa retirada

`BorrowAsync` recebe o ID do exemplar e o código enviado pelo cliente. Primeiro valida o código. Depois de aparar as pontas, aceita de 1 a 30 letras ASCII, algarismos ou hífens. Até um hífen sozinho passa nessa regra de formato. Confirmar se o leitor tem cadastro exigiria outra consulta. Depois cria um `Loan` com o relógio injetado e entrega a tentativa ao port. O resultado leva uma decisão legível, como `AlreadyBorrowed`. O handler conhece os status HTTP e converte esse resultado em `409`. A regra de estado pertence ao domínio e a exclusividade da operação precisa ser garantida onde o estado compartilhado é gravado.

Uma devolução do azul foi registrada às 12h10. O relógio do servidor que atende a retirada seguinte está atrasado e marca 12h05. Há um exemplar livre, mas aceitar esse instante faria dois recibos se sobreporem. Dentro da mesma trava, o catálogo procura uma devolução posterior à nova retirada **do mesmo exemplar**. Se encontrar, devolve `InvalidClock` e o cliente recebe `409` sem novo recibo. Às 12h10 a igualdade é permitida. Uma outra cópia não participa dessa comparação.

O caso de uso obtém a hora pelo `TimeProvider`, que podemos substituir quando precisarmos controlar esse valor em testes. Nas datas de empréstimo, guardamos precisão de microssegundo para obter o mesmo valor na resposta imediata e na leitura pelo PostgreSQL. Um microssegundo tem dez ticks de 100 ns no .NET.

## Uma instância, duas interfaces

Substitua `MemoryCatalog.cs` pelo arquivo abaixo. A versão agora atende `IBookStore` e `ILoanStore`. O código do domínio e da aplicação usa contratos separados. Compartilhar o mesmo adaptador torna possível confirmar a existência do exemplar e inserir o empréstimo sob o mesmo lock no laboratório em memória.

**Arquivo `src/Circula.Infrastructure/MemoryCatalog.cs`**

```csharp
using Circula.Application.Catalog;
using Circula.Application.Circulation;
using Circula.Domain.Catalog;
using Circula.Domain.Circulation;

namespace Circula.Infrastructure;

public sealed class MemoryCatalog : IBookStore, ILoanStore
{
    private readonly Lock gate = new();
    private readonly Dictionary<Guid, Book> books = [];
    private readonly Dictionary<Guid, Loan> loans = [];

    public Task<Book[]> ListAsync(int offset, int limit, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        lock (gate)
        {
            return Task.FromResult(books.Values.OrderBy(book => book.Id)
                .Skip(offset).Take(limit).ToArray());
        }
    }

    public Task<Book?> FindAsync(Guid id, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        lock (gate)
        {
            return Task.FromResult(books.GetValueOrDefault(id));
        }
    }

    public Task AddAsync(Book book, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        lock (gate)
        {
            books.Add(book.Id, book);
            return Task.CompletedTask;
        }
    }

    Task<LoanReceipt?> ILoanStore.FindAsync(Guid id, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        lock (gate)
        {
            var loan = loans.GetValueOrDefault(id);
            return Task.FromResult(loan is null ? null : LoanReceipt.From(loan));
        }
    }

    public Task<BorrowResult> TryBorrowAsync(Loan loan, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        lock (gate)
        {
            if (!books.ContainsKey(loan.BookId))
                return Task.FromResult(new BorrowResult(BorrowStatus.MissingBook));

            if (loans.Values.Any(existing => existing.BookId == loan.BookId && existing.IsActive))
                return Task.FromResult(new BorrowResult(BorrowStatus.AlreadyBorrowed));

            if (loans.Values.Any(existing => existing.BookId == loan.BookId &&
                existing.ReturnedAt > loan.BorrowedAt))
                return Task.FromResult(new BorrowResult(BorrowStatus.InvalidClock));

            loans.Add(loan.Id, loan);
            return Task.FromResult(new BorrowResult(BorrowStatus.Created, LoanReceipt.From(loan)));
        }
    }

    public Task<ReturnStatus> ReturnAsync(Guid loanId, DateTimeOffset now, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        lock (gate)
        {
            if (!loans.TryGetValue(loanId, out var loan))
                return Task.FromResult(ReturnStatus.MissingLoan);

            if (loan.IsActive && now < loan.BorrowedAt)
                return Task.FromResult(ReturnStatus.InvalidClock);

            loan.Return(now);
            return Task.FromResult(ReturnStatus.Returned);
        }
    }
}
```

As interfaces descrevem as operações que cada caso de uso pede ao armazenamento. A versão em memória retorna tarefas já concluídas com `Task.FromResult`. A próxima implementação, com banco, vai esperar I/O. O token recebido pelo endpoint representa o cancelamento da requisição.

As duas interfaces apontam para uma única instância em memória. O lock abrange a verificação e a gravação. Sem ele, duas requisições poderiam consultar o mesmo estado, encontrar o exemplar disponível e inserir empréstimos diferentes. Usar `ConcurrentDictionary` isoladamente não tornaria atômica uma operação que envolve vários passos. Devolvemos a cópia `LoanReceipt` enquanto ainda estamos no lock. Caso entregássemos a instância mutável, a serialização poderia ler um estado que mudou depois de o handler terminar. O lock vale somente dentro deste processo.

| Passo | Tentativa A | Tentativa B |
| --- | --- | --- |
| 1 | Entra no lock e verifica o exemplar | Espera o lock |
| 2 | Insere o empréstimo e libera o lock | Entra e encontra a retirada ativa |
| 3 | Recebe `Created` | Recebe `AlreadyBorrowed` |

Se B entrar primeiro, B ganha. A ordem específica pode variar, e o resultado esperado é um único vencedor. A resposta usa `LoanReceipt`, um retrato construído no interior da região protegida. A API vai serializá-lo depois.

## Organize a borda HTTP

Crie o arquivo abaixo. Os handlers foram agrupados por recurso e agora cobrem todo o contrato. Observe os limites. Um JSON inválido é problema de transporte e binding. Uma retirada recusada porque o exemplar saiu é um resultado de negócio. `ProblemDetails` é a representação HTTP usada para informar a falha ao cliente.

Observe os dois `FindAsync` em `MemoryCatalog`. Eles recebem os mesmos argumentos. O retorno por si só não permite distinguir duas sobrecargas em C#. Por isso escrevemos `ILoanStore.FindAsync` de forma explícita. Uma chamada por `IBookStore` procura um exemplar. Pelo contrato `ILoanStore`, a chamada procura o recibo.

Antes de copiar o arquivo, encontre os dois grupos de rotas e os três comandos que vão exigir permissão de escrita. Vamos chamar `MapCatalog(secure: false)` apenas no laboratório local até o capítulo 13. A partir do 14, usaremos `true`.

**Arquivo `src/Circula.Api/Endpoints.cs`**

```csharp
using Circula.Application.Catalog;
using Circula.Application.Circulation;
using Circula.Domain.Catalog;

namespace Circula.Api;

public sealed record CreateBook(string? Title);
public sealed record CreateLoan(string? MemberCode);

public static class Endpoints
{
    public static void MapCatalog(this IEndpointRouteBuilder app, bool secure)
    {
        var books = app.MapGroup("/books");
        var loans = app.MapGroup("/loans");

        if (secure)
        {
            books.RequireAuthorization();
            loans.RequireAuthorization();
        }

        books.MapGet("/", ListBooks).Produces<Book[]>().ProducesValidationProblem();
        books.MapGet("/{id:guid}", FindBook).Produces<Book>().ProducesProblem(404);
        loans.MapGet("/{id:guid}", FindLoan).Produces<LoanReceipt>().ProducesProblem(404);

        var add = books.MapPost("/", AddBook).Produces<Book>(201).ProducesValidationProblem();
        var borrow = books.MapPost("/{id:guid}/loans", Borrow)
            .Produces<LoanReceipt>(201).ProducesValidationProblem().ProducesProblem(404).ProducesProblem(409);
        var giveBack = loans.MapPut("/{id:guid}/return", GiveBack)
            .Produces(204).ProducesProblem(404).ProducesProblem(409);

        if (secure)
        {
            add.RequireAuthorization("circulation-write");
            borrow.RequireAuthorization("circulation-write");
            giveBack.RequireAuthorization("circulation-write");
        }
    }

    private static async Task<IResult> ListBooks(
        CatalogUseCases catalog, CancellationToken ct, int offset = 0, int limit = 20)
    {
        if (offset < 0 || offset > 10_000 || limit is < 1 or > 100)
        {
            return TypedResults.ValidationProblem(new Dictionary<string, string[]>
            {
                ["pagination"] = ["Use offset de 0 a 10000 e limit de 1 a 100."]
            });
        }

        return TypedResults.Ok(await catalog.ListAsync(offset, limit, ct));
    }

    private static async Task<IResult> FindBook(Guid id, CatalogUseCases catalog, CancellationToken ct)
    {
        var book = await catalog.FindAsync(id, ct);
        return book is null ? TypedResults.NotFound() : TypedResults.Ok(book);
    }

    private static async Task<IResult> AddBook(CreateBook input, CatalogUseCases catalog, CancellationToken ct)
    {
        var book = await catalog.RegisterAsync(input.Title, ct);
        if (book is null)
        {
            return TypedResults.ValidationProblem(new Dictionary<string, string[]>
            {
                ["title"] = ["Use de 1 a 200 unidades UTF-16 após aparar espaços e remova caracteres nulos."]
            });
        }

        return TypedResults.Created($"/books/{book.Id}", book);
    }

    private static async Task<IResult> FindLoan(Guid id, CirculationUseCases circulation, CancellationToken ct)
    {
        var loan = await circulation.FindAsync(id, ct);
        return loan is null ? TypedResults.NotFound() : TypedResults.Ok(loan);
    }

    private static async Task<IResult> Borrow(
        Guid id, CreateLoan input, CirculationUseCases circulation, CancellationToken ct)
    {
        var result = await circulation.BorrowAsync(id, input.MemberCode, ct);
        return result.Status switch
        {
            BorrowStatus.Created when result.Receipt is { } loan =>
                TypedResults.Created($"/loans/{loan.Id}", loan),
            BorrowStatus.InvalidMemberCode => TypedResults.ValidationProblem(new Dictionary<string, string[]>
            {
                ["memberCode"] = ["Use de 1 a 30 letras ASCII, números ou hífens."]
            }),
            BorrowStatus.MissingBook => TypedResults.NotFound(),
            BorrowStatus.InvalidClock =>
                TypedResults.Problem("O relógio do servidor antecede a última devolução.", statusCode: 409),
            BorrowStatus.AlreadyBorrowed =>
                TypedResults.Problem("O exemplar já saiu.", statusCode: StatusCodes.Status409Conflict),
            _ => throw new InvalidOperationException("Resultado de empréstimo inconsistente.")
        };
    }

    private static async Task<IResult> GiveBack(Guid id, CirculationUseCases circulation, CancellationToken ct) =>
        await circulation.ReturnAsync(id, ct) switch
        {
            ReturnStatus.Returned => TypedResults.NoContent(),
            ReturnStatus.MissingLoan => TypedResults.NotFound(),
            ReturnStatus.InvalidClock =>
                TypedResults.Problem("O relógio do servidor antecede o empréstimo.", statusCode: 409),
            _ => throw new InvalidOperationException("Resultado de devolução inconsistente.")
        };
}
```

Substitua `Program.cs` para registrar os dois casos de uso e os dois ports. O arquivo abaixo agora só configura o host e reúne as peças do programa. A definição de `CreateBook` já foi movida para `Endpoints.cs`.

**Arquivo `src/Circula.Api/Program.cs`**

```csharp
using Circula.Api;
using Circula.Application.Catalog;
using Circula.Application.Circulation;
using Circula.Infrastructure;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddProblemDetails();
builder.Services.Configure<RouteHandlerOptions>(options => options.ThrowOnBadRequest = false);
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<MemoryCatalog>();
builder.Services.AddSingleton<IBookStore>(services => services.GetRequiredService<MemoryCatalog>());
builder.Services.AddSingleton<ILoanStore>(services => services.GetRequiredService<MemoryCatalog>());
builder.Services.AddScoped<CatalogUseCases>();
builder.Services.AddScoped<CirculationUseCases>();

var app = builder.Build();
app.UseExceptionHandler();
app.UseStatusCodePages();
app.MapCatalog(secure: false);
app.Run();
```

`WebApplicationBuilder.Services` registra dependências. O framework resolve os casos de uso como serviços, `CancellationToken` a partir da requisição e `CreateBook` do corpo JSON. `Singleton` reutiliza a instância dentro de todo o host. `Scoped` reutiliza dentro do mesmo escopo, que por padrão representa uma requisição Web. `Transient` cria uma instância a cada resolução. Aqui um singleton mantém o catálogo vivo entre requisições. O PostgreSQL assumirá esse papel e o contexto de banco terá outro ciclo de vida.

Registramos `MemoryCatalog` uma vez. Em seguida, as duas interfaces recuperam o mesmo objeto com `GetRequiredService<MemoryCatalog>()`. Se os registros criassem duas instâncias, o catálogo poderia gravar um exemplar no primeiro dicionário e Empréstimos buscá-lo no segundo. Ao migrarmos para PostgreSQL, os adaptadores serão scoped e o estado compartilhado ficará no banco.

Os middlewares no início do pipeline capturam falhas inesperadas ou preenchem respostas de erro que chegariam sem corpo. `ProblemDetails` permite um formato de erro que o cliente identifica regularmente. A validação explícita aqui trata título já aparado e adapta o erro ao contrato. ASP.NET Core 10 também oferece validação declarativa de Minimal APIs com `AddValidation`. Use-a quando atributos representarem as regras necessárias, e preserve validações de negócio onde a decisão acontece. [Validação de Minimal APIs](https://learn.microsoft.com/aspnet/core/release-notes/aspnetcore-10.0?view=aspnetcore-10.0#minimal-apis)

## Exercite a API

Pare o servidor do capítulo 9A, inicie a versão nova em A pelo comando do capítulo 8 e use B para as chamadas. Se preferir os atalhos, na máquina rode `./m run` em A e `./m shell` em B. Mantenha B aberto para reutilizar os IDs. O `jq` da imagem de desenvolvimento extrai os IDs do JSON. No primeiro comando, `curl -f` falha se o HTTP indicar erro e `jq -e` falha se faltar um ID válido como valor JSON. Você também pode ler os IDs manualmente e atribuí-los às variáveis.

```bash
# dev B
BASE=http://127.0.0.1:5086
BOOK_ID=$(curl -fsS -H 'Content-Type: application/json' \
  -d '{"title":"O mapa da lua"}' "$BASE/books" | jq -er '.id')
curl -i "$BASE/books/$BOOK_ID"
curl -i "$BASE/books?offset=0&limit=2"

LOAN_ID=$(curl -fsS -H 'Content-Type: application/json' \
  -d '{"memberCode":"LEITOR-42"}' "$BASE/books/$BOOK_ID/loans" | jq -er '.id')
curl -i -H 'Content-Type: application/json' \
  -d '{"memberCode":"LEITOR-99"}' "$BASE/books/$BOOK_ID/loans"
curl -i -X PUT "$BASE/loans/$LOAN_ID/return"
curl -i -X PUT "$BASE/loans/$LOAN_ID/return"
curl -i "$BASE/loans/$LOAN_ID"
```

A segunda tentativa de retirada recebe `409`. Ambas as devoluções retornam `204`. O último `GET` mostra a data de devolução. O código do leitor fica fora do recibo. Confira se `bookId` é o ID do exemplar e se `id` é o ID do empréstimo.

## Dois cadeados para a mesma estante

Imagine dois atendentes com uma lista de papel para cada um. Mesmo que ninguém mais possa escrever na lista de A enquanto ele trabalha, o que impede B de anotar a mesma retirada na outra folha?

![No mesmo processo, os dois balcões usam a mesma trava e o mesmo catálogo. Em dois processos as travas e os catálogos são independentes.](imagens/balcoes.png)

Em `MemoryCatalog`, `gate` pertence ao objeto. Se criássemos dois objetos, cada um com o mesmo exemplar cadastrado, cada um poderia aceitar uma retirada. Um único catálogo compartilhado permite proteger a procura e a inclusão juntas. Se a trava terminasse logo depois da procura, dois pedidos poderiam descobrir o exemplar livre antes da primeira inclusão.

## Dois balcões, um processo

As chamadas anteriores aconteceram em sequência. Agora que o exemplar foi devolvido, dispare duas tentativas no mesmo terminal. Deixe o bloco terminar antes de reiniciar a API.

```bash
# dev B
retirar() {
  curl -sS -D "balcao-$1.headers" -o /dev/null -w 'HTTP %{http_code}\n' \
    -H 'Content-Type: application/json' \
    -d "{\"memberCode\":\"$1\"}" "$BASE/books/$BOOK_ID/loans"
}
retirar A &
pid_a=$!
retirar B &
pid_b=$!
wait "$pid_a" "$pid_b"
```

Espere um `201` e um `409`, em qualquer ordem. Dois conflitos podem indicar que havia uma retirada ativa antes da disputa. Os pedidos partiram em segundo plano, mas o sistema operacional escolhe quando cada um chega ao servidor. Aqui o `lock` cobre a consulta e a inserção no mesmo processo. O que acontece se os balcões falarem com processos diferentes?

Se quiser tentar de novo com o mesmo exemplar, consulte os cabeçalhos salvos no terminal B. Qual dos balcões recebeu `Location`? Copie o caminho `/loans/...` dessa resposta. O antigo `LOAN_ID` pertence à retirada que já terminou.

```bash
# dev B
grep -i '^Location:' balcao-A.headers balcao-B.headers
# Substitua o exemplo pelo caminho completo que acabou de encontrar.
RECIBO=/loans/COLE-O-ID-AQUI
curl -i "$BASE$RECIBO"
curl -i -X PUT "$BASE$RECIBO/return"
```

Confira se o primeiro pedido mostra o mesmo `bookId` e se o segundo recebe 204. Agora o exemplar está livre para outra disputa.

Pare e suba o processo e repita `curl -i "$BASE/books/$BOOK_ID"`. Espere `404`. O novo processo usa um dicionário vazio. O [capítulo 10](10%20-%20PostgreSQL%20e%20SQL.md) começa justamente com essa diferença entre memória e persistência.
