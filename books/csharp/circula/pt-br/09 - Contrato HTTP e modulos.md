# 9A. Da requisição ao cadastro

A biblioteca recebeu uma doação. A atendente cadastrou o título e quer mandar a um colega o endereço da ficha. Basta dizer que o cadastro deu certo? Guarde essa pergunta até encontrar o cabeçalho `Location` na resposta.

## Mapa do capítulo

- Acompanhar um `POST /books` da entrada JSON até a resposta.
- Separar o endpoint, o caso de uso e o armazenamento.
- Rodar a primeira escrita em memória antes de implementar empréstimos.

## O primeiro caminho completo

No capítulo 8, o exemplar já existia no código. Agora o cliente envia um título. Vamos fazer primeiro o cadastro e a consulta por ID, com cinco passos que você pode seguir no editor.

1. O ASP.NET Core escolhe o handler do `POST /books` e lê o JSON em `CreateBook`.
2. O handler entrega o título a `CatalogUseCases.RegisterAsync`.
3. O caso de uso apara o título, valida a entrada e cria o identificador do exemplar.
4. O caso de uso chama `IBookStore.AddAsync`. A implementação do momento guarda o exemplar em memória.
5. O endpoint devolve `201 Created`. O cabeçalho `Location` indica a URL que você pode consultar para encontrar aquele exemplar.

O HTTP decide como traduzir o resultado em resposta. O caso de uso decide o que precisa ser feito para cadastrar. Para compreender Clean Architecture, observe as dependências no código-fonte. A chamada sai do caso de uso para um objeto concreto em tempo de execução, mas a referência no código da aplicação aponta para a interface que a aplicação declara. A infraestrutura referencia esta interface para implementá-la. Assim, a troca do armazenamento no capítulo 11 terá um lugar específico.

```bash
# dev A
dotnet new classlib --framework net10.0 --output src/Circula.Application
dotnet new classlib --framework net10.0 --output src/Circula.Infrastructure
rm src/Circula.Application/Class1.cs src/Circula.Infrastructure/Class1.cs
dotnet sln Circula.slnx add src/Circula.Application/Circula.Application.csproj src/Circula.Infrastructure/Circula.Infrastructure.csproj
dotnet add src/Circula.Application reference src/Circula.Domain
dotnet add src/Circula.Infrastructure reference src/Circula.Application
dotnet remove src/Circula.Api/Circula.Api.csproj reference src/Circula.Domain/Circula.Domain.csproj
dotnet add src/Circula.Api reference src/Circula.Application src/Circula.Infrastructure
```

| Projeto | O que decide | Referências de projeto |
| --- | --- | --- |
| Domain | Identidade e regras do empréstimo | Nenhuma |
| Application | Casos de uso, validação e contratos de armazenamento | Domain |
| Infrastructure | Implementações em memória e PostgreSQL | Application |
| Api | Contrato HTTP e composição das dependências | Application e Infrastructure |

A tabela mostra referências **diretas**. A API ainda consegue usar `Book` porque os projetos do SDK recebem também as referências transitivas. Siga o caminho `Api → Application → Domain`. Remover o vínculo direto não torna `Book` invisível. Para inspecionar o que acabou de mudar, abra os quatro arquivos `.csproj` e procure `ProjectReference`.

O sentido da dependência é a ideia da **Clean Architecture** que vamos usar. `IBookStore` existe na aplicação e descreve a operação que ela precisa. Quem implementa o contrato é um adaptador externo. O domínio pode ser testado sem carregar o ASP.NET Core ou um provider de banco. O host conhece os adaptadores só para compor o programa. A pasta do código expressa essa decisão, e as referências entre projetos ajudam o compilador a preservá-la.

**Arquivo `src/Circula.Application/Catalog/CatalogUseCases.cs`**

```csharp
using Circula.Domain.Catalog;

namespace Circula.Application.Catalog;

public interface IBookStore
{
    Task<Book[]> ListAsync(int offset, int limit, CancellationToken ct);
    Task<Book?> FindAsync(Guid id, CancellationToken ct);
    Task AddAsync(Book book, CancellationToken ct);
}

public sealed class CatalogUseCases(IBookStore store)
{
    public Task<Book[]> ListAsync(int offset, int limit, CancellationToken ct) =>
        store.ListAsync(offset, limit, ct);

    public Task<Book?> FindAsync(Guid id, CancellationToken ct) =>
        store.FindAsync(id, ct);

    public async Task<Book?> RegisterAsync(string? input, CancellationToken ct)
    {
        var title = input?.Trim();
        if (title is null || title.Length is < 1 or > 200 || title.Contains('\0'))
            return null;

        var book = new Book(Guid.NewGuid(), title);
        await store.AddAsync(book, ct);
        return book;
    }
}
```

`IBookStore` é o *port* que o caso de uso usa para gravar e consultar. O contrato lista as operações que serão necessárias no catálogo. Nesta etapa, o HTTP só usa cadastro e consulta por ID. Título em branco retorna `null` antes que o adaptador seja chamado. A API vai converter esse resultado em `400`. O limite de `Length` usa unidades UTF-16, como vimos no capítulo 2B.

## Implemente o armazenamento do catálogo

**Arquivo `src/Circula.Infrastructure/MemoryCatalog.cs`**

```csharp
using Circula.Application.Catalog;
using Circula.Domain.Catalog;

namespace Circula.Infrastructure;

public sealed class MemoryCatalog : IBookStore
{
    private readonly Lock gate = new();
    private readonly Dictionary<Guid, Book> books = [];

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
}
```

O dicionário pertence à instância do adaptador. O `lock` coordena os acessos quando várias requisições chegam ao mesmo processo. Como o trabalho termina em memória, os métodos retornam uma tarefa já concluída. A interface assíncrona permite ao futuro adaptador aguardar a rede e o PostgreSQL.

## Ligue o adaptador a dois endpoints

**Arquivo `src/Circula.Api/Program.cs`**

```csharp
using Circula.Application.Catalog;
using Circula.Infrastructure;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddProblemDetails();
builder.Services.Configure<RouteHandlerOptions>(options => options.ThrowOnBadRequest = false);
builder.Services.AddSingleton<IBookStore, MemoryCatalog>();
builder.Services.AddScoped<CatalogUseCases>();

var app = builder.Build();
app.UseExceptionHandler();
app.UseStatusCodePages();

app.MapPost("/books", async Task<IResult> (CreateBook input, CatalogUseCases catalog, CancellationToken ct) =>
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
});

app.MapGet("/books/{id:guid}", async Task<IResult> (Guid id, CatalogUseCases catalog, CancellationToken ct) =>
{
    var book = await catalog.FindAsync(id, ct);
    return book is null ? TypedResults.NotFound() : TypedResults.Ok(book);
});

app.Run();

public sealed record CreateBook(string? Title);
```

`AddSingleton<IBookStore, MemoryCatalog>()` ensina ao contêiner de dependências qual tipo usar quando alguém pedir `IBookStore`. Há uma instância de armazenamento por processo. Por isso um `GET` iniciado depois do `POST` vê o mesmo dicionário. `CatalogUseCases` é *scoped*, isto é, uma requisição tem seu próprio escopo. O caso de uso recebe o armazenamento pelo construtor. No handler, o ASP.NET Core resolve o caso de uso pelo registro, o token pela requisição e o objeto de entrada pelo corpo JSON.

Há dois caminhos até uma resposta `400`. Se o cliente nem terminar o JSON, o ASP.NET Core não consegue construir `CreateBook`. A opção `ThrowOnBadRequest = false` permite devolver `400` diretamente nessa etapa. Em `Development`, uma exceção de leitura capturada pelo nosso tratamento genérico de falhas poderia acabar em `500`. Se o JSON for válido, o caso de uso ainda pode recusar um título em branco. [Comportamento de ThrowOnBadRequest](https://learn.microsoft.com/dotnet/api/microsoft.aspnetcore.routing.routehandleroptions.throwonbadrequest?view=aspnetcore-10.0)

## Confira antes de avançar

Pare a API anterior e inicie esta versão com o comando do capítulo 8. Na máquina, você pode usar `./m run`. O processo novo começa com outro catálogo em memória. Use a sessão B de `dev` para comparar as duas entradas.

```bash
# dev B
BASE=http://127.0.0.1:5086
curl -sS -i -H 'Content-Type: application/json' \
  -d '{"title":"  O mapa da lua  "}' "$BASE/books"
curl -sS -i -H 'Content-Type: application/json' \
  -d '{"title":"   "}' "$BASE/books"
```

A primeira resposta é `201`, com o título já aparado. Copie o caminho do cabeçalho `Location`, acrescente ao endereço base e faça um `GET`. Você deve receber `200` com o mesmo ID. A segunda chamada retorna `400` com um campo `errors.title`. Coloque um breakpoint em `RegisterAsync` ou leia o código seguindo os cinco passos iniciais. Em qual deles a validação encerrou a tentativa?

Mantenha o ponto de interrupção e envie um JSON incompleto. Você deve receber `400` sem entrar em `RegisterAsync`. Na tentativa com o título em branco, a execução chegou até o passo 3. O mesmo status pode vir de lugares diferentes.

```bash
# dev B
curl -i -H 'Content-Type: application/json' -d '{"title":' "$BASE/books"
```

No [capítulo 9B](09b%20-%20Emprestimos%20e%20contrato%20HTTP.md) vamos adicionar a regra de empréstimo e explicar como as duas áreas compartilham o mesmo armazenamento em memória.
