# 5. Busca, filtros e paginação no catálogo

## Mapa do capítulo

- Definir o que o cliente precisa saber além dos itens de uma página.
- Compor uma consulta com EF Core e apontar onde ela se transforma em comandos para o PostgreSQL.
- Buscar uma parte do nome, aplicar filtros e distinguir texto literal de caracteres especiais do `ILIKE`.
- Paginar em uma ordem estável e conferir o total, a página e as opções de filtro.
- Ler o SQL executado e testar os resultados e os erros pelo HTTP.

## Decida o contrato antes de escrever a consulta

Ana procura uma camiseta da Roslyn. Ela digita `roslyn` e depois seleciona `Camiseta`. A aplicação precisa devolver os produtos que atendem às duas condições, dizer quantos produtos foram encontrados e informar quais categorias e marcas podem ser selecionadas. Se Bruno abrir a segunda página, ele precisa de uma regra de ordenação que defina quais itens já apareceram na primeira.

Continue na pasta do capítulo 4, com a migration `Catalog` gerada e o volume do PostgreSQL preservado. Vamos implementar as consultas e decidir o formato da resposta. Para a leitura em etapas, mantemos o JSON de `/health/live` do capítulo anterior e reservamos o registro do OpenAPI para o capítulo 6. A consulta usa a mesma tabela e o mesmo seed, então o banco continua com a migration que você já aplicou.

| Entrada ou saída | Decisão de contrato |
| --- | --- |
| `q` | Procura uma parte do nome sem distinguir maiúsculas de minúsculas. Espaços nas pontas são removidos. Se houver texto para buscar, a entrada original tem limite de 120 unidades UTF-16, contadas por `string.Length`. |
| `category` e `brand` | Filtram pelo valor exato da categoria e da marca. Use os valores que a própria API oferece. Parâmetros vazios ou só com espaços ficam sem efeito. |
| `page` | É um inteiro. O padrão é `1`, o intervalo aceito pelo cálculo é de `1` a `10000` e cada página comporta 12 itens. Valores inteiros fora desse intervalo são ajustados para o limite mais próximo. |
| `items` e `count` | `items` tem os produtos da página. `count` tem o total de produtos ativos que correspondem aos filtros, mesmo quando a página pedida está vazia. |
| `categories` e `brands` | Mostram opções de todo o catálogo ativo. A busca pode não encontrar nenhum produto e ainda fornecer opções para começar outra consulta. |
| Detalhe por ID | `GET /api/catalog/{id}` devolve o produto ativo. Um ID ausente ou de um produto inativo recebe `404`. |

A listagem passa de um array para um objeto que contém o array e seus metadados. Isso muda o contrato de quem já consumia `GET /api/catalog`. Aqui temos apenas o laboratório. Se uma aplicação já estivesse em uso, precisaríamos coordenar a mudança com os consumidores ou manter disponível a forma que eles esperam enquanto a interface migra.

## Implemente a consulta no módulo de catálogo

```bash
mkdir -p src/Shop.Api/Catalog
```

**Arquivo `src/Shop.Api/Catalog/CatalogEndpoints.cs`**

```csharp
using Microsoft.EntityFrameworkCore;
using Shop.Api.Persistence;
using Shop.Domain.Catalog;

namespace Shop.Api.Catalog;

public sealed record CatalogItem(int Id, string Name, string Description, string Category, string Brand,
    string Image, decimal Price, int Available, bool Active, Guid Revision);
public sealed record CatalogPage(IReadOnlyList<CatalogItem> Items, int Count, int Page, int PageSize,
    IReadOnlyList<string> Categories, IReadOnlyList<string> Brands);

internal static class CatalogEndpoints
{
    public static void MapCatalog(this RouteGroupBuilder api)
    {
        var catalog = api.MapGroup("/catalog").WithTags("Catálogo");
        catalog.MapGet("/", (ShopDb db, string? q, string? category, string? brand, int? page, CancellationToken ct) =>
            List(db, q, category, brand, page, ct)).WithName("getCatalog").ProducesProblem(400);
        catalog.MapGet("/{id:int}", async (int id, ShopDb db, CancellationToken ct) =>
            View(await db.Products.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id && x.Active, ct)
                ?? throw HttpErrors.Missing("Produto não encontrado."))).WithName("getProduct").ProducesProblem(404);
    }

    private static async Task<CatalogPage> List(ShopDb db, string? q, string? category, string? brand,
        int? page, CancellationToken ct)
    {
        const int pageSize = 12;
        var number = Math.Clamp(page ?? 1, 1, 10_000);
        var visible = db.Products.AsNoTracking().Where(x => x.Active);
        var query = visible;

        if (!string.IsNullOrWhiteSpace(q))
        {
            if (q.Length > 120) throw HttpErrors.Invalid("A busca aceita até 120 caracteres.");
            var pattern = "%" + q.Trim().Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_") + "%";
            query = query.Where(x => EF.Functions.ILike(x.Name, pattern, "\\"));
        }

        if (!string.IsNullOrWhiteSpace(category)) query = query.Where(x => x.Category == category);
        if (!string.IsNullOrWhiteSpace(brand)) query = query.Where(x => x.Brand == brand);

        var count = await query.CountAsync(ct);
        var pageProducts = await query.OrderBy(x => x.Id)
            .Skip((number - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        var items = pageProducts.Select(View).ToArray();
        var categories = await visible.Select(x => x.Category).Distinct().Order().ToArrayAsync(ct);
        var brands = await visible.Select(x => x.Brand).Distinct().Order().ToArrayAsync(ct);
        return new(items, count, number, pageSize, categories, brands);
    }

    private static CatalogItem View(Product product) => new(product.Id, product.Name, product.Description, product.Category,
        product.Brand, product.Image, product.Price, product.Available, product.Active, product.Revision);
}
```

`CatalogItem` e `CatalogPage` são os DTOs da resposta. `record` fornece as propriedades nomeadas na declaração. `View` escolhe o que a API serializa, de modo que acrescentar uma propriedade em `Product` não a publica automaticamente. `CatalogPage` agrupa os itens, o tamanho da página e a informação que a interface precisa para calcular quantas páginas existem. O JSON usa `camelCase`, então `PageSize` vira `pageSize`.

`MapCatalog` é um método de extensão para `RouteGroupBuilder`. Ele agrupa as rotas de leitura em `/catalog` e deixa o `Program.cs` dizer onde esse grupo entra. O ASP.NET Core converte os parâmetros `q`, `category`, `brand` e `page` da query string, resolve `ShopDb` pela injeção de dependência e fornece um token de cancelamento ligado à requisição. No detalhe, `id:int` seleciona essa rota quando o segmento pode ser interpretado como inteiro. Como a consulta usa a chave primária e o estado ativo, esperamos zero ou um resultado. [Parameter binding em Minimal APIs](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/minimal-apis/parameter-binding?view=aspnetcore-10.0)

### Leia o LINQ em duas etapas

`visible` é um `IQueryable<Product>`. Ele descreve a consulta aos produtos ativos. Cada `Where` devolve uma nova consulta que inclui a condição anterior. Depois de aplicar os filtros, `query` descreve o subconjunto e `visible` ainda descreve todos os produtos ativos. É por isso que uma categoria pode aparecer nas opções mesmo quando nenhum de seus produtos está na página atual.

Uma chamada a `CountAsync`, `ToListAsync` ou `ToArrayAsync` materializa um resultado. Na listagem normal há quatro comandos no banco, executados na ordem do código. Primeiro vem a contagem dos produtos filtrados. Depois vem a página ordenada. Por fim vêm as duas listas de valores distintos. O `Select(View)` após `ToListAsync` só converte para DTO os produtos que já chegaram naquela página. A filtragem, a ordenação e o recorte acontecem no banco. O `DbContext` pertence à requisição, e as operações são aguardadas uma de cada vez porque ele não suporta consultas simultâneas na mesma instância.

Essa escolha atende a uma vitrine pequena. Quatro consultas têm um custo e podem observar estados diferentes se outra operação alterar o catálogo no meio da requisição. Se `count` e `items` precisassem refletir exatamente o mesmo instante, teríamos de definir uma garantia adicional no banco, por exemplo usar uma transação com um snapshot comum para as leituras. Aqui priorizamos a simplicidade e medimos primeiro o custo e o comportamento. [Níveis de isolamento no PostgreSQL](https://www.postgresql.org/docs/18/transaction-iso.html)

### Separe o texto de busca do padrão SQL

O `ILike` oferecido pelo Npgsql traduz para `ILIKE` no PostgreSQL. No padrão, `%` representa zero ou mais caracteres e `_` representa um caractere. Acrescentamos `%` nas duas pontas para encontrar o termo em qualquer parte do nome. Os três `Replace` tratam a entrada como texto literal. Primeiro escapamos a própria barra invertida. Depois escapamos `%` e `_`. Se a pessoa digitar `%`, o padrão passa a procurar um sinal de porcentagem dentro do nome. A barra invertida é o caractere de escape explícito da operação. [Traduções de LINQ no Npgsql](https://www.npgsql.org/efcore/mapping/translations.html) · [Pattern matching no PostgreSQL](https://www.postgresql.org/docs/18/functions-matching.html)

O Npgsql envia o padrão e os valores de filtro como parâmetros do comando. O escape dos curingas tem outra função. Ele define o que o PostgreSQL deve encontrar dentro do nome. Aspas de shell e codificação de URL também pertencem a outras fronteiras. Nos exercícios, `curl --data-urlencode` cuida da URL, enquanto a aplicação cuida do padrão que será avaliado no banco.

### Defina o sentido de uma página

`Skip((number - 1) * pageSize)` descarta as posições que pertencem às páginas anteriores. Na página `2`, descartamos 12 e solicitamos até 12 mais. `OrderBy(x => x.Id)` define uma ordem única. Se ordenássemos só por preço, produtos com preços iguais poderiam trocar de posição. Uma ordenação por preço precisaria de um desempate estável, como `OrderBy(x => x.Price).ThenBy(x => x.Id)`.

Usamos paginação por **offset** porque a vitrine pode saltar diretamente para uma página numerada. Em páginas profundas o banco ainda precisa percorrer as posições anteriores. Inserções ou remoções entre dois cliques também podem deslocar posições e causar repetições ou omissões. Em uma interface que só pede o próximo grupo de itens, paginação por cursor pode usar o último ID visto, como `WHERE "Id" > @lastId ORDER BY "Id" LIMIT 12`. Essa mudança alteraria o que a API pede ao cliente e como o cliente navega. [Paginação no EF Core](https://learn.microsoft.com/en-us/ef/core/querying/pagination)

## Ligue as rotas e transforme os erros em respostas

**Arquivo `src/Shop.Api/HttpErrors.cs`**

```csharp
namespace Shop.Api;

public sealed class ShopException(int status, string message) : Exception(message)
{
    public int Status { get; } = status;
}

internal static class HttpErrors
{
    public static ShopException Invalid(string message) => new(400, message);
    public static ShopException Missing(string message) => new(404, message);
}
```

**Arquivo `src/Shop.Api/Program.cs`**

```csharp
using Microsoft.EntityFrameworkCore;
using Shop.Api;
using Shop.Api.Catalog;
using Shop.Api.Persistence;

var task = args.FirstOrDefault() is "migrate" or "seed-demo" ? args[0] : null;
var builder = WebApplication.CreateBuilder(task is null ? args : args[1..]);
builder.Services.AddDbContext<ShopDb>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("Shop")));
builder.Services.AddProblemDetails();
builder.Services.Configure<RouteHandlerOptions>(options => options.ThrowOnBadRequest = false);
builder.Services.AddHealthChecks().AddCheck<DatabaseHealth>("postgres", tags: ["ready"]);
var app = builder.Build();

if (task is not null)
{
    await DatabaseTasks.Run(app, task);
    return;
}

app.UseExceptionHandler();
app.UseStatusCodePages();
app.MapGet("/health/live", () => TypedResults.Ok(new { status = "ok" }));
app.MapHealthChecks("/health/ready", new() { Predicate = check => check.Tags.Contains("ready") });

var api = app.MapGroup("/api").AddEndpointFilter(async (invocation, next) =>
{
    try
    {
        return await next(invocation);
    }
    catch (ShopException error)
    {
        return Results.Problem(error.Message, statusCode: error.Status);
    }
});
api.MapCatalog();
app.Run();
```

O filtro executa o handler e transforma `ShopException` em `Problem Details`, uma resposta estruturada que inclui status e detalhe. As chamadas `ProducesProblem` descrevem os status das rotas para a documentação que faremos na próxima etapa. O domínio continua sem depender de tipos HTTP. [Erros em Minimal APIs](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/error-handling-api?view=aspnetcore-10.0)

Um erro como `page=abc` acontece antes de o handler receber os parâmetros. No ambiente `Development`, com `ThrowOnBadRequest` habilitado, a conversão pode lançar uma exceção que o middleware genérico devolve como `500`. Configuramos `ThrowOnBadRequest = false` para que o binding retorne `400` diretamente nos dois ambientes. `UseStatusCodePages`, junto com `AddProblemDetails`, preenche o corpo de uma resposta de erro que ainda estiver vazia. Assim o cliente pode distinguir uma entrada inválida de uma falha interna. [RouteHandlerOptions.ThrowOnBadRequest](https://learn.microsoft.com/en-us/dotnet/api/microsoft.aspnetcore.routing.routehandleroptions.throwonbadrequest?view=aspnetcore-10.0)

Suba o ambiente e aguarde `ready`. Os arquivos da API mudaram, mas as dependências e a migration continuam as do capítulo 4.

```bash
bash scripts/setup-local.sh
./m curl -fsS --retry 20 --retry-all-errors --retry-delay 1 http://127.0.0.1:5214/health/ready
./m curl -fsS http://127.0.0.1:5214/api/catalog
./m dotnet test Shop.slnx --no-restore
```

Na base de demonstração, procure `count: 12`, `page: 1`, `pageSize: 12` e 12 objetos dentro de `items`. A resposta inclui `Camiseta` em `categories` e `Roslyn` em `brands`.

## Observe o SQL que saiu da aplicação

Faça uma chamada com os três filtros e capture o log da API. A variável guarda o horário antes da requisição. O log do EF Core já registra os comandos da aplicação neste laboratório.

```bash
since=$(date -u +%Y-%m-%dT%H:%M:%SZ)
./m curl -fsS --get http://127.0.0.1:5214/api/catalog \
  --data-urlencode 'q=roslyn' \
  --data-urlencode 'category=Camiseta' \
  --data-urlencode 'brand=Roslyn'
docker compose logs --no-color --since "$since" api
```

O log mostra os quatro comandos abaixo para essa chamada, aqui formatados para leitura. `@p5` recebe o limite de 12, e `@p` recebe o deslocamento, que vale zero na primeira página. O provedor pode escolher outros nomes para esses parâmetros.

```sql
SELECT count(*)::int
FROM products AS p
WHERE p."Active" AND p."Name" ILIKE @pattern ESCAPE '\'
  AND p."Category" = @category AND p."Brand" = @brand;

SELECT p."Id", p."Active", p."Available", p."Brand", p."Category",
       p."Description", p."Image", p."Name", p."Price", p."Revision"
FROM products AS p
WHERE p."Active" AND p."Name" ILIKE @pattern ESCAPE '\'
  AND p."Category" = @category AND p."Brand" = @brand
ORDER BY p."Id"
LIMIT @p5 OFFSET @p;

SELECT p0."Category"
FROM (
    SELECT DISTINCT p."Category"
    FROM products AS p
    WHERE p."Active"
) AS p0
ORDER BY p0."Category";

SELECT p0."Brand"
FROM (
    SELECT DISTINCT p."Brand"
    FROM products AS p
    WHERE p."Active"
) AS p0
ORDER BY p0."Brand";
```

Comece comparando os dois `WHERE`. Os filtros são iguais porque o total e a página usam a mesma base. `LIMIT` e `OFFSET` só afetam os itens. Nas listas de opções, a única condição é `Active`. O log padrão mostra marcadores para os valores de parâmetros. Você consegue diagnosticar se o filtro foi traduzido sem habilitar a exibição dos dados enviados por clientes. [Logging do EF Core](https://learn.microsoft.com/en-us/ef/core/logging-events-diagnostics/simple-logging)

Uma busca `%termo%` funciona bem para o seed de 12 produtos. Para uma base muito maior, confira o plano de execução com `EXPLAIN` e meça quanto custa fazer cada consulta. Se a busca por trecho ficar cara, um índice de trigramas pode ajudar. Ele tem custo de armazenamento e manutenção, então use uma carga representativa para comparar as duas situações. [Índices com `pg_trgm`](https://www.postgresql.org/docs/18/pgtrgm.html)

## Exercícios

### 1. Compare o termo, os filtros e as opções disponíveis

```bash
./m curl -fsS --get http://127.0.0.1:5214/api/catalog --data-urlencode 'q=RoSlYn'
./m curl -fsS --get http://127.0.0.1:5214/api/catalog --data-urlencode 'brand=Cup<T>'
./m curl -fsS --get http://127.0.0.1:5214/api/catalog --data-urlencode 'q=%'
./m curl -fsS --get http://127.0.0.1:5214/api/catalog --data-urlencode 'q=_'
```

`RoSlYn` encontra `Roslyn Red Sheet` e `Roslyn Red T-Shirt`. Quando você adiciona `category=Camiseta` e `brand=Roslyn` como no teste dos logs, sobra só a camiseta. A busca por marca `Cup<T>` encontra os dois produtos dessa marca. Os sinais `%` e `_` produzem `count: 0` no seed, pois nenhum nome os contém. Mesmo assim, `categories` e `brands` trazem as opções conhecidas. Numa busca de biblioteca, esse mesmo raciocínio decide se autores e gêneros continuam visíveis após um resultado vazio.

### 2. Faça aparecer uma segunda página

Os 12 produtos iniciais cabem na primeira página. Insira duas linhas de exercício no seu banco local com uma marca e uma categoria próprias. O `WHERE NOT EXISTS` evita repetir as mesmas linhas se rodar o comando outra vez no laboratório.

```bash
docker compose exec -T database psql -U shop -d eshop -v ON_ERROR_STOP=1 <<'SQL'
INSERT INTO products ("Name", "Description", "Category", "Brand", "Image", "Price", "Available", "Active", "Revision")
SELECT 'Amostra de paginação ' || n, 'Linha do exercício', 'Laboratório', 'Tucanuvem Lab',
       '/catalog/1.png', 1.00, 0, true, gen_random_uuid()
FROM generate_series(1, 2) AS series(n)
WHERE NOT EXISTS (
    SELECT 1 FROM products p
    WHERE p."Brand" = 'Tucanuvem Lab' AND p."Name" = 'Amostra de paginação ' || n
)
ORDER BY n;
SQL
./m curl -fsS 'http://127.0.0.1:5214/api/catalog?page=1'
./m curl -fsS 'http://127.0.0.1:5214/api/catalog?page=2'
./m curl -fsS 'http://127.0.0.1:5214/api/catalog?page=3'
./m curl -fsS 'http://127.0.0.1:5214/api/catalog?page=0'
./m curl -fsS 'http://127.0.0.1:5214/api/catalog?page=10001'
```

As amostras reutilizam a imagem do primeiro produto, que chega com o catálogo no capítulo 7. `Tucanuvem Lab` é uma marca fictícia usada para separar as amostras dos produtos da loja. Antes de apagar as amostras, filtre pela marca `Tucanuvem Lab` com `./m curl -fsS --get http://127.0.0.1:5214/api/catalog --data-urlencode 'brand=Tucanuvem Lab' --data-urlencode 'page=2'`. Preveja o total e quantos itens aparecerão nessa página. Repita com `page=1`. Só as duas amostras passam pelo filtro, ambas na primeira página. A segunda existe como consulta e devolve uma lista vazia com total dois. Compare com pedir um produto inexistente no exercício seguinte. Volte agora às consultas sem filtro.

O total é `14` em todas as chamadas. A primeira página mantém os 12 produtos do seed. A segunda tem só as duas amostras, em ordem de ID. A terceira tem `items: []`. A consulta com `0` resulta em `page: 1`, e a consulta com `10001` resulta em `page: 10000` com `items: []`. O tamanho dos resultados e o número da página são informações diferentes. Também é possível devolver uma página vazia sem concluir que o catálogo inteiro está vazio.

Remova as duas linhas de exercício antes de seguir.

```bash
docker compose exec -T database psql -U shop -d eshop -v ON_ERROR_STOP=1 <<'SQL'
DELETE FROM products
WHERE "Brand" = 'Tucanuvem Lab' AND "Category" = 'Laboratório'
  AND "Name" IN ('Amostra de paginação 1', 'Amostra de paginação 2');
SQL
```

### 3. Teste a consulta por ID e os erros de entrada

```bash
./m curl -fsS http://127.0.0.1:5214/api/catalog/2
./m curl -i http://127.0.0.1:5214/api/catalog/999999
./m curl -i 'http://127.0.0.1:5214/api/catalog?page=abc'
long_query=$(printf '%0121d' 0)
./m curl -i --get http://127.0.0.1:5214/api/catalog --data-urlencode "q=$long_query"
```

No seed, o ID `2` é a caneca. O ID inexistente devolve `404` com o detalhe `Produto não encontrado.`. O valor `abc` devolve `400` porque o binding espera um inteiro. O termo de 121 caracteres também devolve `400`, neste caso com o detalhe `A busca aceita até 120 caracteres.`. Compare o status e o detalhe de cada resposta para descobrir qual fronteira rejeitou o pedido.

Ainda no banco de demonstração, oculte a caneca e confira as duas rotas. Em seguida, volte a ativá-la.

```bash
docker compose exec -T database psql -U shop -d eshop -v ON_ERROR_STOP=1 \
  -c 'UPDATE products SET "Active" = false WHERE "Id" = 2;'
./m curl -i http://127.0.0.1:5214/api/catalog/2
./m curl -fsS http://127.0.0.1:5214/api/catalog
docker compose exec -T database psql -U shop -d eshop -v ON_ERROR_STOP=1 \
  -c 'UPDATE products SET "Active" = true WHERE "Id" = 2;'
```

O detalhe retorna `404` e a listagem passa a ter `count: 11`. O mesmo critério de visibilidade vale para a coleção e para o acesso direto. A restrição pertence à consulta do servidor, de modo que a pessoa que conhece o endereço recebe a mesma política aplicada à vitrine.

### 4. Escolha a paginação de outra aplicação

Uma agenda ordena compromissos por horário, e vários podem começar na mesma hora. Desenhe a chave de ordenação que evita empates, escolha se a interface deve saltar para um número de página e explique o que pode mudar se alguém inserir um compromisso entre dois cliques.

Uma solução é ordenar por `(StartAt, Id)`. Uma interface com salto direto pode usar offset e aceitar os deslocamentos quando a agenda mudar. Uma interface de «ver mais» pode enviar o par do último compromisso como cursor. Nesse caso a próxima consulta usa a mesma ordem e começa depois daquele par. O critério de decisão vem do que o usuário precisa fazer e da estabilidade que a consulta pode oferecer.

## Confira e guarde

Confirme que o catálogo voltou aos 12 produtos de demonstração e encerre o ambiente preservando o volume.

```bash
./m curl -fsS http://127.0.0.1:5214/api/catalog
docker compose down
```

Você já consegue prever a resposta para uma combinação de filtros e apontar no SQL onde o banco conta, ordena e recorta os itens. No próximo capítulo vamos formalizar esse contrato com OpenAPI e gerar um cliente para o frontend.

[Voltar ao capítulo 4](04%20-%20Catalogo%20no%20PostgreSQL.md) · [Sumário](Sum%C3%A1rio.md) · [Próximo capítulo · OpenAPI e o cliente da loja](06%20-%20OpenAPI%20e%20o%20cliente%20da%20loja.md)
