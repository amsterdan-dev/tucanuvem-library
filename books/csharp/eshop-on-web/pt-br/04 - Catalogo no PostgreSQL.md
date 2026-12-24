# 4. Catálogo no PostgreSQL com EF Core

## Mapa do capítulo

- Escolher quais dados devem sobreviver ao processo e quais responsabilidades continuam no domínio.
- Mapear `Product` para uma tabela PostgreSQL com EF Core e verificar o SQL gerado.
- Gerar e aplicar a primeira migration antes de liberar o tráfego para a API.
- Popular um banco de desenvolvimento com seed e observar o que acontece ao rodá-lo de novo.
- Provar a persistência dos dados e distinguir uma API viva de uma API pronta para atender.

## Escolha quem guarda o estado

No catálogo anterior, cada processo criava uma caneca e um moletom de exemplo a partir do código. Se o estoque mudasse durante aquela execução, um reinício recriaria os objetos com os valores iniciais. Se subíssemos duas instâncias da API, cada uma teria sua própria cópia do array. Precisamos escolher um lugar em que o saldo e os demais dados do produto possam ser guardados e consultados por ambas.

Vamos usar o PostgreSQL como armazenamento do catálogo. O EF Core faz o mapeamento entre os tipos C# e as tabelas, traduz as consultas e organiza as escritas. O provedor `Npgsql.EntityFrameworkCore.PostgreSQL` conhece os tipos e o dialeto SQL do PostgreSQL. A regra `Product.CanReserve` ainda pertence ao domínio. O `ShopDb` decidirá como representar `Product` no banco, e o PostgreSQL garantirá que uma escrita respeite as restrições da tabela. Cada camada consegue responder a uma pergunta diferente sobre o mesmo produto. [Provedor PostgreSQL para EF Core](https://www.npgsql.org/efcore/)

Parta do projeto que ficou no final do capítulo 3, com a projeção temporária do exercício desfeita. Vamos guardar doze produtos e recuperá-los mesmo depois de trocar o processo da API.

## Mapeie o produto e explique as restrições

Crie as pastas a partir da raiz da loja.

```bash
mkdir -p src/Shop.Api/Persistence .config scripts
```

**Arquivo `src/Shop.Api/Shop.Api.csproj`**

```xml
<Project Sdk="Microsoft.NET.Sdk.Web">
  <ItemGroup><ProjectReference Include="../Shop.Domain/Shop.Domain.csproj" /></ItemGroup>
  <ItemGroup>
    <PackageReference Include="Microsoft.EntityFrameworkCore.Design" PrivateAssets="all" />
    <PackageReference Include="Microsoft.EntityFrameworkCore" />
    <PackageReference Include="Microsoft.EntityFrameworkCore.Relational" />
    <PackageReference Include="Npgsql.EntityFrameworkCore.PostgreSQL" />
  </ItemGroup>
</Project>
```

**Arquivo `Directory.Packages.props`**

```xml
<Project>
  <PropertyGroup>
    <ManagePackageVersionsCentrally>true</ManagePackageVersionsCentrally>
  </PropertyGroup>
  <ItemGroup>
    <PackageVersion Include="Microsoft.EntityFrameworkCore.Design" Version="10.0.16" />
    <PackageVersion Include="Microsoft.EntityFrameworkCore" Version="10.0.16" />
    <PackageVersion Include="Microsoft.EntityFrameworkCore.Relational" Version="10.0.16" />
    <PackageVersion Include="Npgsql.EntityFrameworkCore.PostgreSQL" Version="10.0.4" />
    <PackageVersion Include="Microsoft.NET.Test.Sdk" Version="18.13.0" />
    <PackageVersion Include="xunit.v3" Version="3.2.2" />
    <PackageVersion Include="xunit.runner.visualstudio" Version="3.1.5" />
  </ItemGroup>
</Project>
```

As dependências ficam no projeto que usa o banco. `Microsoft.EntityFrameworkCore` fornece o contexto e o change tracker. `Relational` fornece recursos compartilhados pelos provedores relacionais, como o mapeamento para tabelas. `Design` serve à ferramenta que vai gerar a migration. `PrivateAssets="all"` evita que esse pacote seja exposto como dependência transitiva. Os testes do domínio ainda referenciam somente sua biblioteca e as ferramentas de teste.

**Arquivo `src/Shop.Api/Persistence/ShopDb.cs`**

```csharp
using Microsoft.EntityFrameworkCore;
using Shop.Domain.Catalog;

namespace Shop.Api.Persistence;

public sealed class ShopDb(DbContextOptions<ShopDb> options) : DbContext(options)
{
    public DbSet<Product> Products => Set<Product>();

    protected override void OnModelCreating(ModelBuilder models)
    {
        var product = models.Entity<Product>().ToTable("products", table =>
        {
            table.HasCheckConstraint("product_available", "\"Available\" >= 0");
            table.HasCheckConstraint("product_price", "\"Price\" >= 0");
        });
        product.Property(x => x.Price).HasPrecision(12, 2);
        product.Property(x => x.Revision).IsConcurrencyToken();
        product.Property(x => x.Name).HasMaxLength(120);
        product.Property(x => x.Description).HasMaxLength(1500);
        product.Property(x => x.Category).HasMaxLength(80);
        product.Property(x => x.Brand).HasMaxLength(80);
        product.Property(x => x.Image).HasMaxLength(250);
    }
}
```

`DbContext` representa uma unidade de trabalho. Ele conhece o modelo, configura o acesso ao banco e acompanha alterações nas entidades carregadas para escrita. `Products` é um `DbSet<Product>`, o ponto de partida para consultar a tabela ou registrar uma entidade para inserção. A propriedade pode parecer uma coleção, mas uma expressão LINQ formada a partir dela pode ser traduzida em SQL. A consulta só é enviada quando pedimos o resultado, por exemplo com `ToListAsync`. [Vida útil do DbContext](https://learn.microsoft.com/en-us/ef/core/dbcontext-configuration/)

O mapeamento chama a tabela de `products`. Por convenção, `Id` vira a chave primária e o provedor configura a geração do valor inteiro no banco. `numeric(12,2)` admite 12 dígitos no total e dois depois da vírgula. Os limites de texto tornam parte do contrato de escrita explícita no schema. As aspas escapadas em `\"Available\"` e `\"Price\"` mantêm os nomes com maiúscula tal como o provedor cria as colunas do PostgreSQL. [Propriedades das entidades no EF Core](https://learn.microsoft.com/en-us/ef/core/modeling/entity-properties)

`CanReserve` responde se uma quantidade é elegível com o estado lido. A constraint `product_available` bloqueia um saldo negativo mesmo se uma escrita chegar por SQL sem passar pelo método C#. A constraint de preço faz o mesmo para preços negativos. Já `IsConcurrencyToken` instrui o EF Core a comparar o valor original de `Revision` ao fazer atualizações ou exclusões rastreadas. Ele só distinguirá revisões diferentes se a operação de escrita atualizar essa propriedade conforme a política da aplicação. Vamos decidir essa política quando houver edição de produtos e concorrência no checkout. [Concorrência otimista no EF Core](https://learn.microsoft.com/en-us/ef/core/saving/concurrency)

## Separe a tarefa de preparar o banco da API

**Arquivo `src/Shop.Api/Persistence/DatabaseHealth.cs`**

```csharp
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Shop.Api.Persistence;

internal sealed class DatabaseHealth(ShopDb db) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken ct = default)
    {
        if (!await db.Database.CanConnectAsync(ct)) return HealthCheckResult.Unhealthy("PostgreSQL unavailable.");
        return (await db.Database.GetPendingMigrationsAsync(ct)).Any()
            ? HealthCheckResult.Unhealthy("Apply database migrations.") : HealthCheckResult.Healthy();
    }
}
```

**Arquivo `src/Shop.Api/Persistence/DatabaseTasks.cs`**

```csharp
using Microsoft.EntityFrameworkCore;
using Shop.Domain.Catalog;

namespace Shop.Api.Persistence;

internal static class DatabaseTasks
{
    public static async Task Run(WebApplication app, string task)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ShopDb>();
        if (task == "migrate")
        {
            await db.Database.MigrateAsync();
            return;
        }
        if (task == "seed-demo")
        {
            if (!app.Environment.IsDevelopment()) throw new InvalidOperationException("Demo seed requires Development.");
            if (await db.Products.AnyAsync()) return;
            (string Name, string Category, string Brand, decimal Price)[] products =
            [
                (".NET Bot Black Sweatshirt", "Moletom", ".NET", 19.50m),
                (".NET Black & White Mug", "Caneca", ".NET", 8.50m),
                ("Prism White T-Shirt", "Camiseta", "Prism", 12m),
                (".NET Foundation Sweatshirt", "Moletom", ".NET", 12m),
                ("Roslyn Red Sheet", "Adesivo", "Roslyn", 8.50m),
                (".NET Blue Sweatshirt", "Moletom", ".NET", 12m),
                ("Roslyn Red T-Shirt", "Camiseta", "Roslyn", 12m),
                ("Kudu Purple Sweatshirt", "Moletom", "Kudu", 8.50m),
                ("Cup<T> White Mug", "Caneca", "Cup<T>", 12m),
                (".NET Foundation Sheet", "Adesivo", ".NET", 12m),
                ("Cup<T> Sheet", "Adesivo", "Cup<T>", 8.50m),
                ("Prism White T-Shirt · Classic", "Camiseta", "Prism", 12m)
            ];
            db.Products.AddRange(products.Select((product, index) => new Product
            {
                Name = product.Name, Description = $"{product.Category} da coleção {product.Brand}.",
                Category = product.Category, Brand = product.Brand, Price = product.Price,
                Available = 20, Image = $"/catalog/{index + 1}.png"
            }));
            await db.SaveChangesAsync();
        }
    }
}
```

O escopo explícito dá à tarefa um `ShopDb` que é descartado ao terminar. `migrate` aplica as migrations ainda pendentes. `seed-demo` é uma tarefa de desenvolvimento que carrega dados para navegar na loja. Ela consulta se existe algum produto e só insere quando a tabela está vazia. `AddRange` registra as entidades no change tracker. A escrita acontece em `SaveChangesAsync`, que nesta operação aplica os `INSERT`s em uma transação. Os IDs vêm do PostgreSQL. `Active` e `Revision` recebem os valores da classe `Product`. [Salvar dados no EF Core](https://learn.microsoft.com/en-us/ef/core/saving/basic) · [Transações com EF Core](https://learn.microsoft.com/en-us/ef/core/saving/transactions)

Vamos ter um inicializador por ambiente. A checagem `AnyAsync` torna a repetição sequencial segura para o laboratório. Se duas tarefas de seed rodassem ao mesmo tempo, ambas poderiam observar uma tabela vazia. Um seed concorrente precisaria de outra garantia, como uma chave única de negócio combinada com uma operação que trate conflitos. Separar seed de migration também evita colocar produtos de demonstração em todos os bancos que receberem o schema.

**Arquivo `src/Shop.Api/Program.cs`**

```csharp
using Microsoft.EntityFrameworkCore;
using Shop.Api.Persistence;

var task = args.FirstOrDefault() is "migrate" or "seed-demo" ? args[0] : null;
var builder = WebApplication.CreateBuilder(task is null ? args : args[1..]);
builder.Services.AddDbContext<ShopDb>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("Shop")));
builder.Services.AddProblemDetails();
builder.Services.AddHealthChecks().AddCheck<DatabaseHealth>("postgres", tags: ["ready"]);
var app = builder.Build();

if (task is not null)
{
    await DatabaseTasks.Run(app, task);
    return;
}

app.UseExceptionHandler();
app.MapGet("/health/live", () => TypedResults.Ok(new { status = "ok" }));
app.MapHealthChecks("/health/ready", new() { Predicate = check => check.Tags.Contains("ready") });
app.MapGet("/api/catalog", async (ShopDb db, CancellationToken ct) => TypedResults.Ok(
    await db.Products.AsNoTracking()
        .Where(product => product.Active)
        .OrderBy(product => product.Id)
        .ToListAsync(ct)));
app.Run();
```

`AddDbContext` registra o contexto com uma vida útil por escopo. O handler recebe um contexto da requisição, faz a consulta e devolve o resultado. `AsNoTracking` informa ao EF Core que essa leitura não será usada para salvar alterações. O filtro de ativos e a ordenação por ID chegam ao PostgreSQL antes da materialização. `ct` permite que a requisição cancelada sinalize o cancelamento do comando. A lista ainda tem o formato simples do capítulo 3 e pode incluir um item ativo com saldo zero. [Consultas rastreadas e sem rastreamento](https://learn.microsoft.com/en-us/ef/core/querying/tracking)

`migrate` e `seed-demo` exercitam o mesmo mapeamento que a rota, mas terminam antes de abrir o servidor HTTP. No modo normal, `live` verifica o processo e mantém o JSON anterior. `ready` verifica o acesso ao PostgreSQL e se o binário conhece alguma migration ainda pendente. O sucesso de `ready` diz que essas verificações passaram. A listagem ainda precisa de um teste próprio para verificar o contrato do catálogo. [Health checks no ASP.NET Core](https://learn.microsoft.com/en-us/aspnet/core/host-and-deploy/health-checks?view=aspnetcore-10.0)

## Gere e leia a primeira migration

**Arquivo `.config/dotnet-tools.json`**

```json
{
  "version": 1,
  "isRoot": true,
  "tools": {
    "dotnet-ef": { "version": "10.0.16", "commands": ["dotnet-ef"] }
  }
}
```

O manifesto fixa a ferramenta usada para gerar o código de migration. Ela roda no SDK, junto com o projeto que configura o `ShopDb`. Use `./m shell` para executar as duas etapas no mesmo ambiente. O restore atualiza os lockfiles com as dependências que adicionamos. O comando `migrations add` precisa ser executado uma vez a partir da sua versão do capítulo 3, antes de aplicar a migration.

```bash
./m dotnet restore Shop.slnx --force-evaluate
./m dotnet restore Shop.slnx --locked-mode
./m shell -ec '
  dotnet tool restore
  dotnet ef migrations add Catalog --project src/Shop.Api --output-dir Persistence/Migrations
  dotnet ef migrations script 0 Catalog --project src/Shop.Api --output .local/catalog.sql
'
```

`--project` aponta para o projeto que contém o `ShopDb` e receberá o código gerado. Neste laboratório ele também é o projeto de inicialização, cuja configuração o CLI usa para instanciar o contexto. `--output-dir` grava os arquivos sob o projeto da API. Ao gerar a migration, o EF compara o modelo atual com seu snapshot. Como essa é a primeira, a comparação produz a criação da tabela. O comando `script` traduz as operações da migration em SQL para você ler em `.local/catalog.sql`. Até aqui não inicializamos um banco. [Referência do dotnet ef](https://learn.microsoft.com/en-us/ef/core/cli/dotnet) · [Migrations no EF Core](https://learn.microsoft.com/en-us/ef/core/managing-schemas/migrations/)

| Arquivo gerado | O que conferir |
| --- | --- |
| `<data>_Catalog.cs` | `Up` cria `products`, sua chave e as constraints. `Down` remove a tabela e, portanto, os dados nela guardados. |
| `<data>_Catalog.Designer.cs` | Guarda metadados da migration e como o modelo fica após aplicá-la. |
| `ShopDbModelSnapshot.cs` | Registra o modelo atual e serve de base para gerar a próxima migration. |
| `.local/catalog.sql` | Mostra `CREATE TABLE`, `numeric(12,2)`, `CHECK` e o registro correspondente em `__EFMigrationsHistory`. |

O prefixo dos arquivos é a data em que você gerou a mudança. Mantenha os dois arquivos de `Catalog` junto do retrato do modelo, o `ModelSnapshot`. Se fechar o terminal, o histórico continua na pasta.

## Suba os três serviços em ordem

**Arquivo `.gitignore`**

```text
**/bin/
**/obj/
.env
.local/
```

Se seu repositório já tem `.gitignore`, acrescente as linhas que faltam. O `.env` guardará a senha gerada para o banco local. O Dockerfile continua excluindo `.env*` e `.local` do contexto de build.

**Arquivo `compose.yaml`**

```yaml
name: eshop-livro
x-api: &api
  build:
    context: .
    dockerfile: Dockerfile.api
  environment:
    ASPNETCORE_ENVIRONMENT: Development
    ConnectionStrings__Shop: Host=database;Database=eshop;Username=shop;Password=${POSTGRES_PASSWORD:?Run scripts/setup-local.sh};GSS Encryption Mode=Disable
services:
  database:
    image: postgres:18.7-alpine
    environment:
      POSTGRES_USER: shop
      POSTGRES_DB: eshop
      POSTGRES_PASSWORD: ${POSTGRES_PASSWORD:?Run scripts/setup-local.sh}
    volumes:
      - postgres-data:/var/lib/postgresql
    healthcheck:
      test: ["CMD", "pg_isready", "-h", "127.0.0.1", "-U", "shop", "-d", "eshop"]
      interval: 3s
      timeout: 3s
      retries: 20
  init:
    <<: *api
    depends_on:
      database:
        condition: service_healthy
    entrypoint: ["/bin/sh", "-ec"]
    command: ["dotnet Shop.Api.dll migrate && dotnet Shop.Api.dll seed-demo"]
  api:
    <<: *api
    depends_on:
      init:
        condition: service_completed_successfully
    ports:
      - 127.0.0.1:${ESHOP_API_PORT:-5214}:8080
volumes:
  postgres-data:
```

O Compose usa `database` como nome acessível dentro da rede do projeto. `ConnectionStrings__Shop` corresponde à chave hierárquica `ConnectionStrings:Shop`. Só a API publica uma porta no computador. O PostgreSQL 18 usa um diretório de dados com a versão sob `/var/lib/postgresql`. Montamos o volume nesse caminho pai. Parar ou remover o container deixa os arquivos do PostgreSQL no volume nomeado. [Imagem oficial do PostgreSQL](https://hub.docker.com/_/postgres) · [Volumes no Docker](https://docs.docker.com/engine/storage/volumes/)

`x-api` guarda a configuração compartilhada pelos dois serviços .NET. `init` espera que `pg_isready` confirme que o PostgreSQL aceita conexões por TCP e então usa a imagem da aplicação para rodar migration e seed até concluir. `&&` faz o seed depender do sucesso da migration. A API espera o `init` sair com sucesso. O health check do banco verifica se o servidor está aceitando conexões. A aplicação é quem verifica as migrations pendentes. [Ordem de inicialização no Docker Compose](https://docs.docker.com/compose/how-tos/startup-order/)

O manifesto do livro deixa o Compose nomear a imagem de cada serviço. Assim, o `compose.dev.yaml` dos capítulos anteriores pode escolher o estágio `development` só para `api`, enquanto `init` continua usando a imagem publicada. As chaves de proteção ganharão seu próprio volume quando a loja precisar reconhecer um visitante no capítulo 9.

## E se o Docker falhar na primeira partida?

Uma senha vazia num arquivo recém-criado pode prender você num ciclo. O banco recusa a senha e a próxima execução vê um arquivo existente. Queremos poder corrigir a causa e tentar de novo. Antes de escrever qualquer arquivo, gere 24 bytes aleatórios num container sem rede. Teste o formato sem imprimir a senha.

```bash
# Balcão · exercício
(
  set -e
  valor=$(docker run --rm --network none node:24-bookworm-slim \
    node -p "require('node:crypto').randomBytes(24).toString('hex')")
  [[ $valor =~ ^[0-9a-f]{48}$ ]] && echo "48 dígitos hexadecimais"
)
```

Cada byte produz dois dígitos. Guarde a operação em `scripts/local-key.sh`. Quem chama `new_key` recebe o valor pela saída padrão. O `|| return 1` interrompe a função se o container falhar.

```bash
# Balcão · scripts/local-key.sh
# Inclua este arquivo em Bash com "source". Nunca mostre o valor gerado.
new_key() {
    local value
    value=$(docker run --rm --network none node:24-bookworm-slim \
        node -p "require('node:crypto').randomBytes(24).toString('hex')") || return 1
    [[ $value =~ ^[0-9a-f]{48}$ ]] || return 1
    printf '%s\n' "$value"
}
```

**Arquivo `scripts/setup-local.sh`**

```bash
#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."
source scripts/local-key.sh

files=(-f compose.yaml)
mode=(-d)
prepare=false
for option in "$@"; do
    case "$option" in
        --watch) files+=(-f compose.dev.yaml); mode=(--watch) ;;
        --prepare) prepare=true ;;
        *) printf 'Uso: %s [--prepare] [--watch]\n' "$0" >&2; exit 2 ;;
    esac
done

if [[ -v POSTGRES_PASSWORD ]]; then
    echo 'POSTGRES_PASSWORD já existe no terminal. Use um terminal exclusivo para a loja e execute unset POSTGRES_PASSWORD antes de tentar novamente.' >&2
    exit 1
fi
if [[ ! -e .env && ! -L .env ]]; then
    password=$(new_key)
    (umask 077; set -o noclobber; printf 'POSTGRES_PASSWORD=%s\n' "$password" > .env)
    unset password
fi
if [[ ! -f .env ]] || ! docker compose --env-file .env "${files[@]}" config -q 2>/dev/null; then
    echo 'Configuração inválida. Confira POSTGRES_PASSWORD em .env. Preserve o arquivo e recupere a senha original se o banco já existir.' >&2
    exit 1
fi
if $prepare; then exit 0; fi
exec docker compose --env-file .env "${files[@]}" up --build "${mode[@]}"
```

`password=$(new_key)` termina antes de abrirmos o arquivo. `umask 077` restringe a leitura à sua conta e `noclobber` impede sobrescrever um arquivo criado em paralelo. `config -q` verifica a configuração sem mostrar a senha. Esse teste não tenta entrar no banco.

Se o terminal já tiver `POSTGRES_PASSWORD`, o preparador para antes de criar o arquivo. O Compose dá prioridade à variável do terminal. Em um terminal exclusivo para o laboratório, execute `unset POSTGRES_PASSWORD` e repita a preparação. Preserve o `.env` que inicializou o volume. Essa operação só remove a variável da sessão atual. Use o mesmo terminal para os exercícios e deixe `COMPOSE_ENV_FILES` e `COMPOSE_DISABLE_ENV_FILE` sem definição. Assim os comandos diretos do Compose também leem o arquivo local.

Na primeira vez, com a pasta ainda sem `.env`, simule uma conexão impossível apenas no primeiro comando. O endereço vale só para essa execução. Se já tiver dados, pule a simulação.

```bash
# Balcão · exercício
DOCKER_HOST=unix:///sem-docker-balcao.sock ./m up --prepare
test ! -e .env && echo "Nenhum arquivo parcial"
./m up --prepare
./m up --prepare
```

A primeira execução deve falhar. As duas últimas devem aceitar o mesmo arquivo. Se o arquivo estiver incompleto, pare e procure a configuração original antes de mexer em um banco existente. As variáveis `POSTGRES_*` da imagem inicializam o usuário e o banco no primeiro uso do volume. Trocar o texto da senha no `.env` depois disso não muda a senha que já foi gravada pelo PostgreSQL. Mantenha o `.env` junto ao ambiente local enquanto estiver usando aquele volume.

```bash
bash scripts/setup-local.sh
docker compose ps -a
./m curl -fsS --retry 20 --retry-all-errors --retry-delay 1 http://127.0.0.1:5214/health/ready
./m curl -fsS http://127.0.0.1:5214/api/catalog
./m dotnet test Shop.slnx --no-restore
```

O `init` deve aparecer como encerrado com código `0`, e `ready` deve responder `Healthy`. O catálogo deve conter 12 objetos. Procure a caneca e os dois produtos com Roslyn no nome. O teste do domínio continua verde porque `CanReserve` tem o mesmo contrato. Os exercícios seguintes verificam comportamentos que aquele teste unitário, sozinho, não observa.

## Qual regra continua valendo quando alguém ignora a API?

Um produto com saldo negativo deixaria a loja prometer o que não pode entregar. Mesmo uma alteração direta no banco deve respeitar o limite. Chamamos de **invariante** uma condição que precisa permanecer verdadeira após cada mudança concluída. Vamos tentar quebrar duas delas.

## Exercícios

### 1. Faça o PostgreSQL proteger duas regras

Veja a migration aplicada e confirme a quantidade de produtos que o seed gravou. Passe o SQL ao `psql` dentro do serviço `database`. `-T` dispensa o terminal interativo e `ON_ERROR_STOP=1` propaga um erro SQL para o comando do Compose.

```bash
docker compose exec -T database psql -U shop -d eshop -v ON_ERROR_STOP=1 <<'SQL'
SELECT "MigrationId" FROM "__EFMigrationsHistory";
SELECT count(*) AS produtos FROM products;
SQL
```

Você deve ver uma migration terminada em `_Catalog` e `12` produtos. Agora tente duas escritas inválidas em comandos independentes.

```bash
docker compose exec -T database psql -U shop -d eshop -v ON_ERROR_STOP=1 \
  -c 'UPDATE products SET "Available" = -1 WHERE "Id" = 2;'
docker compose exec -T database psql -U shop -d eshop -v ON_ERROR_STOP=1 \
  -c 'UPDATE products SET "Price" = -1 WHERE "Id" = 2;'
```

O primeiro comando falha indicando `product_available`. O segundo falha indicando `product_price`. O PostgreSQL rejeita cada instrução no momento da escrita. Isso importa quando um importador, um script de manutenção ou outra aplicação tem acesso à mesma tabela.

### 2. Recrie os containers e confira o seed

Mude temporariamente o saldo da caneca no banco do laboratório. Depois derrube os containers e recrie o ambiente. Use `down` sem `-v` para preservar o volume com os dados.

```bash
docker compose exec -T database psql -U shop -d eshop -v ON_ERROR_STOP=1 \
  -c 'UPDATE products SET "Available" = 7 WHERE "Id" = 2;'
docker compose down
bash scripts/setup-local.sh
./m curl -fsS --retry 20 --retry-all-errors --retry-delay 1 http://127.0.0.1:5214/api/catalog
docker compose exec -T database psql -U shop -d eshop -v ON_ERROR_STOP=1 <<'SQL'
SELECT count(*) AS produtos FROM products;
SELECT "Available", "Revision" FROM products WHERE "Id" = 2;
SQL
```

O catálogo tem os mesmos 12 itens, e a caneca volta com saldo `7` e a revisão guardada no banco. O `init` roda de novo. A migration já consta no histórico e a tabela tem produtos, então o seed termina sem duplicar ou substituir os registros. No capítulo passado, reiniciar o processo construía os produtos de novo. Agora a resposta confirma que consultamos o estado persistido.

### 3. Pare o banco e observe o contrato de saúde

Faça uma tabela com as colunas “banco ativo”, “banco parado” e “banco recuperado”. Em cada etapa consulte `./m curl -i http://127.0.0.1:5214/health/live` e a mesma URL terminada em `ready` no lugar de `live`. Dê ao banco tempo de voltar a aceitar conexões. Qual das respostas justificaria tirar esta cópia da loja do atendimento? Qual mostra que ela ainda consegue responder a uma pergunta simples?

Com os dois serviços rodando, pare só o PostgreSQL e consulte as duas rotas de saúde. `-i` mostra também o status HTTP. Depois suba o banco e espere a prontidão voltar.

```bash
docker compose stop database
./m curl -i http://127.0.0.1:5214/health/live
./m curl -i --max-time 25 http://127.0.0.1:5214/health/ready
docker compose up -d database
./m curl -fsS --max-time 25 --retry 20 --retry-all-errors --retry-delay 1 http://127.0.0.1:5214/health/ready
```

`live` deve responder `200` com `{"status":"ok"}`, e `ready` deve responder `503` enquanto o banco estiver parado. Depois que o PostgreSQL volta a aceitar conexões, `ready` volta a `200` sem recriar o processo da API. Em outro backend, use essa distinção para sinalizar a indisponibilidade de uma dependência sem confundi-la com a queda do processo que recebe tráfego.

Acompanhe o código HTTP antes, durante e depois. A consulta ao processo deve continuar em `200`. A que depende do banco passa de `200` a `503` e volta a `200`. São as duas perguntas que separamos no capítulo 1. A primeira mede se o processo está vivo, ou **liveness**. A segunda mede se ele está pronto para atender, ou **readiness**. [Verificações de saúde no ASP.NET Core](https://learn.microsoft.com/aspnet/core/host-and-deploy/health-checks?view=aspnetcore-10.0)

### 4. Decida o que entra no schema e o que entra no seed

Imagine que a loja precise guardar se cada produto aceita retirada presencial. Escreva qual parte mudaria em `Product`, qual mudança esperaria ver no SQL da migration e em que lugar colocaria dados fictícios de dois produtos que aceitam retirada.

Uma solução seria adicionar uma propriedade ao modelo, decidir explicitamente o valor para os registros que já existem e gerar uma migration que adiciona a coluna preservando esses registros. O seed de desenvolvimento poderia atribuir o valor desejado aos dados de demonstração. Como ele só popula uma tabela vazia, rever exemplos em uma base existente exigiria uma operação de dados deliberada. Essa pergunta aparece sempre que uma mudança estrutural precisa conviver com dados que já têm valor.

## Confira e guarde

Volte o saldo da caneca ao valor inicial e encerre o laboratório mantendo o volume para o capítulo seguinte.

```bash
docker compose exec -T database psql -U shop -d eshop -v ON_ERROR_STOP=1 \
  -c 'UPDATE products SET "Available" = 20 WHERE "Id" = 2 AND "Available" = 7;'
docker compose down
```

Você deve conseguir seguir o caminho da listagem até o SQL, explicar por que o seed pode rodar outra vez no mesmo volume e localizar uma falha de conexão, migration ou regra de escrita. No próximo capítulo, vamos usar esse banco para buscar, filtrar e paginar os produtos.

[Voltar ao capítulo 3](03%20-%20Catalogo%20em%20memoria.md) · [Sumário](Sum%C3%A1rio.md) · [Próximo capítulo · Busca, filtros e paginação](05%20-%20Busca%20filtros%20e%20paginacao.md)
