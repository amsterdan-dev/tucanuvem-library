# 6. OpenAPI e o cliente da loja

## Mapa do capítulo

- Separar o contrato HTTP da documentação que uma pessoa lê e do cliente que o frontend chama.
- Expor e exportar o OpenAPI a partir das rotas reais do ASP.NET Core.
- Gerar tipos, funções e URLs com Orval usando o Node no Docker.
- Conferir o que muda no TypeScript quando o contrato do backend muda.

## Declare o que o cliente pode pedir

No capítulo 5 você já conseguia chamar a lista e o detalhe pelo `curl`. Quando a interface for escrita em TypeScript, ela precisará conhecer o nome de cada parâmetro, o formato dos produtos e as respostas de erro. Se alguém trocar `pageSize` por `size`, queremos ver o impacto no cliente antes que a mudança chegue ao navegador.

**OpenAPI** descreve a API em um documento que ferramentas conseguem ler. Uma operação associa um método a um caminho e descreve parâmetros e respostas. O `operationId` dá à operação um nome dentro do documento. Nossos `WithName("getCatalog")` e `WithName("getProduct")` fornecem nomes que o gerador pode reaproveitar. O schema de `CatalogPage` descreve os campos da resposta. O contrato é a informação que vamos versionar e comparar. A operação que o PostgreSQL usa internamente pode mudar, desde que o backend continue fazendo o que prometeu pelo HTTP. [Geração de OpenAPI no ASP.NET Core](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/openapi/aspnetcore-openapi?view=aspnetcore-10.0)

Parta da pasta do capítulo 5 e mantenha o volume do PostgreSQL. Usaremos o mesmo contrato de leitura e a mesma divisão entre backend, cliente gerado e storefront. Neste capítulo vamos até o cliente gerado. O navegador entrará no próximo.

## Publique o contrato que as rotas descrevem

**Arquivo `Directory.Packages.props`**

```xml
<Project>
  <PropertyGroup>
    <ManagePackageVersionsCentrally>true</ManagePackageVersionsCentrally>
  </PropertyGroup>
  <ItemGroup>
    <PackageVersion Include="Microsoft.AspNetCore.OpenApi" Version="10.0.16" />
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

**Arquivo `src/Shop.Api/Shop.Api.csproj`**

```xml
<Project Sdk="Microsoft.NET.Sdk.Web">
  <ItemGroup><ProjectReference Include="../Shop.Domain/Shop.Domain.csproj" /></ItemGroup>
  <ItemGroup>
    <PackageReference Include="Microsoft.AspNetCore.OpenApi" />
    <PackageReference Include="Microsoft.EntityFrameworkCore.Design" PrivateAssets="all" />
    <PackageReference Include="Microsoft.EntityFrameworkCore" />
    <PackageReference Include="Microsoft.EntityFrameworkCore.Relational" />
    <PackageReference Include="Npgsql.EntityFrameworkCore.PostgreSQL" />
  </ItemGroup>
</Project>
```

**Arquivo `src/Shop.Api/Program.cs`**

```csharp
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi;
using Shop.Api;
using Shop.Api.Catalog;
using Shop.Api.Persistence;

var task = args.FirstOrDefault() is "migrate" or "seed-demo" ? args[0] : null;
var builder = WebApplication.CreateBuilder(task is null ? args : args[1..]);
builder.Services.AddDbContext<ShopDb>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("Shop")));
builder.Services.AddProblemDetails();
builder.Services.Configure<RouteHandlerOptions>(options => options.ThrowOnBadRequest = false);
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.NumberHandling = System.Text.Json.Serialization.JsonNumberHandling.Strict);
builder.Services.AddOpenApi(options => options.OpenApiVersion = OpenApiSpecVersion.OpenApi3_0);
builder.Services.AddHealthChecks().AddCheck<DatabaseHealth>("postgres", tags: ["ready"]);
var app = builder.Build();

if (task is not null)
{
    await DatabaseTasks.Run(app, task);
    return;
}

app.UseExceptionHandler();
app.UseStatusCodePages();
if (app.Environment.IsDevelopment()) app.MapOpenApi();
app.MapGet("/health/live", () => TypedResults.Ok(new { status = "ok" })).ExcludeFromDescription();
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

`AddOpenApi` registra a geração do documento. `MapOpenApi` expõe o documento em `/openapi/v1.json`, com `v1` como nome padrão. Escolhemos explicitamente OpenAPI 3.0 para fornecer ao gerador de cliente um formato conhecido. O tratamento estrito de números mantém propriedades JSON como `price` com o contrato de número. Incluímos as operações que o storefront consome. O relatório de liveness continua disponível para operação e fica fora do documento. A condição `Development` mantém a exportação no laboratório. Em uma equipe, a geração pode acontecer na CI e produzir um artefato versionado.

## Prepare o workspace do frontend

```bash
mkdir -p contracts apps/storefront/src/api
```

O repositório continua tendo uma solução .NET na raiz. Na mesma raiz, o `package.json` declara um **npm workspace** para o frontend. A solução organiza e compila projetos C#, e o workspace resolve as dependências JS e permite rodar scripts no pacote certo. O Docker Compose continua responsável pela execução conjunta. Assim cada ferramenta representa o que conhece, e a versão do backend e a do seu consumidor podem evoluir no mesmo commit.

**Arquivo `package.json`**

```json
{
  "name": "eshop-livro",
  "private": true,
  "workspaces": ["apps/storefront"],
  "engines": { "node": "^24.0.0 || ^26.0.0" },
  "scripts": {
    "build": "npm run build -w @shop/storefront",
    "check": "npm run check -w @shop/storefront",
    "generate:client": "npm run generate:client -w @shop/storefront",
    "test:e2e": "playwright test"
  },
  "devDependencies": { "@playwright/test": "1.66.0" }
}
```

**Arquivo `apps/storefront/package.json`**

```json
{
  "name": "@shop/storefront",
  "private": true,
  "type": "module",
  "scripts": {
    "dev": "vite",
    "build": "vite build",
    "check": "tsc --noEmit",
    "generate:client": "orval"
  },
  "dependencies": {
    "@tanstack/solid-router": "1.170.44",
    "@tanstack/solid-start": "1.170.1",
    "lucide-solid": "1.90.0",
    "nitro": "3.0.261211-rc",
    "solid-js": "1.9.20"
  },
  "devDependencies": {
    "@types/node": "26.6.12",
    "orval": "8.53.0",
    "typescript": "7.0.2",
    "vite": "8.4.2",
    "vite-plugin-solid": "2.11.17"
  }
}
```

Declaramos desde já as versões que os capítulos 7 e 8 usarão. Os scripts da raiz encaminham a tarefa ao pacote nomeado. Gere o `package-lock.json` uma vez com esses manifests e guarde-o no Git junto com o código. Os builds seguintes usarão `npm ci` para instalar o grafo que ficou registrado.

**Arquivo `apps/storefront/tsconfig.json`**

```json
{
  "compilerOptions": {
    "target": "ES2022",
    "lib": ["ES2022", "DOM", "DOM.Iterable"],
    "module": "ESNext",
    "moduleResolution": "Bundler",
    "jsx": "preserve",
    "jsxImportSource": "solid-js",
    "types": ["vite/client", "node"],
    "strict": true,
    "skipLibCheck": true,
    "noEmit": true
  },
  "include": ["src", "vite.config.ts", "orval.config.ts"]
}
```

`strict` liga as verificações de tipos do nosso código. `noEmit` deixa a compilação do JavaScript para o Vite. `jsxImportSource` informa de onde vêm os tipos JSX. Os tipos de Node e navegador existem no mesmo projeto, mas a divisão entre servidor e navegador será feita pelo TanStack Start no capítulo seguinte.

Acrescente estas seis linhas ao fim do `.gitignore` do capítulo 4. Confira também o `.dockerignore`. O arquivo do capítulo 1 já exclui os seis diretórios, mesmo onde falta a barra final. Isso deixa os resultados de instalação e build fora do controle de versão e do contexto Docker. Os lockfiles e os arquivos de contrato fazem parte do código que queremos guardar.

```text
**/node_modules/
**/.output/
**/.tanstack/
**/.nitro/
**/test-results/
**/playwright-report/
```

## Gere o cliente e confira o resultado

**Arquivo `apps/storefront/orval.config.ts`**

```typescript
import { defineConfig } from 'orval'

export default defineConfig({
  shop: {
    input: '../../contracts/openapi.json',
    output: {
      target: './src/api/generated.ts',
      client: 'fetch',
      override: { mutator: { path: './src/api/http.ts', name: 'shopFetch' } },
    },
  },
})
```

**Arquivo `apps/storefront/src/api/http.ts`**

```typescript
export class ShopHttpError extends Error {
  constructor(readonly status: number, message: string) {
    super(message)
  }
}

type ShopRequestOptions = RequestInit & { shopOrigin?: string }

export async function shopFetch<T>(path: string, options: ShopRequestOptions = {}): Promise<T> {
  const { shopOrigin, ...init } = options
  const headers = new Headers(init.headers)
  headers.set('Accept', 'application/json, application/problem+json')
  const response = await fetch(shopOrigin ? new URL(path, shopOrigin) : path, {
    ...init,
    headers,
    cache: 'no-store',
    redirect: 'error',
  })
  const data = response.headers.get('content-type')?.includes('json') ? await response.json() : undefined
  if (!response.ok) {
    throw new ShopHttpError(response.status, data?.detail ?? data?.title ?? 'Não foi possível consultar a loja.')
  }
  return { data, status: response.status, headers: response.headers } as T
}
```

O Orval recebe o documento e escreve `generated.ts`. Ali ficam os tipos e as funções com os caminhos das operações. `shopFetch` é o **mutator**, a função usada para transportar a requisição. Por enquanto ela atende às leituras do catálogo. O gerador compõe a URL e o mutator concentra a origem do servidor, os cabeçalhos e a forma de tratar os erros. O `as T` adapta o resultado ao formato gerado. TypeScript verifica os usos em tempo de compilação. Ele não valida em runtime se cada campo recebido no JSON corresponde ao schema. Essa é uma razão para testar a API real e o cliente juntos. [Configuração do Orval](https://orval.dev/docs/reference/configuration/output/) · [Cliente Fetch](https://orval.dev/docs/guides/fetch/)

O navegador vai usar um cliente em TypeScript. O Node permite rodar as ferramentas que geram e verificam esse código. Teste primeiro o ambiente. O `-i` mantém a entrada aberta para podermos entregar um pequeno programa pelo terminal.

```bash
# Balcão · exercício
mkdir -p .local/npm
docker run --rm -i --user "$(id -u):$(id -g)" -v "$PWD:/workspace" -w /workspace \
  -e HOME=/tmp -e npm_config_cache=/workspace/.local/npm node:24-bookworm-slim node --version
```

Acrescente estes dois comandos antes de `*)` em `m`. Só a palavra que escolhe o programa muda. Assim você pode rodar `./m npm --version` ou passar um programa para `./m node` sem editar o atalho.

```bash
# Balcão · comando
  node|npm)
    mkdir -p .local/npm
    exec docker run "${work[@]}" -i -e HOME=/tmp -e npm_config_cache=/workspace/.local/npm \
      node:24-bookworm-slim "$cmd" "$@" ;;
```

```bash
./m dotnet restore Shop.slnx --force-evaluate
./m dotnet restore Shop.slnx --locked-mode
bash scripts/setup-local.sh
./m curl --fail --silent --show-error --retry 20 --retry-all-errors --retry-delay 1 \
  http://127.0.0.1:5214/openapi/v1.json -o contracts/openapi.next.json && \
  mv contracts/openapi.next.json contracts/openapi.json
./m npm install --no-fund
./m npm run generate:client
./m npm run check
```

O restore atualiza o lockfile da API porque acrescentamos o pacote OpenAPI. A migration existente basta. Exportamos primeiro para um arquivo intermediário e trocamos o documento da geração depois de uma resposta HTTP bem-sucedida. A partir daí o Orval consegue gerar o cliente a partir do arquivo, mesmo com os containers da loja desligados.

## Exercícios

### 1. Compare a API com o contrato

```bash
./m node --input-type=module <<'JS'
import assert from 'node:assert/strict'
import { readFileSync } from 'node:fs'
const spec = JSON.parse(readFileSync('contracts/openapi.json', 'utf8'))
assert.match(spec.openapi, /^3\.0\./)
assert.equal(spec.paths['/api/catalog'].get.operationId, 'getCatalog')
assert.equal(spec.paths['/api/catalog/{id}'].get.operationId, 'getProduct')
assert.equal(spec.components.schemas.CatalogItem.properties.price.type, 'number')
console.log('Operações e preço conferidos.')
JS
./m curl -fsS --get http://127.0.0.1:5214/api/catalog --data-urlencode 'brand=Cup<T>'
```

O script verifica nomes de operações e tipo do preço no documento. A chamada seguinte usa uma marca com caracteres que precisam ser codificados e recebe dois itens. Confira no `generated.ts` onde a função `getCatalog` cria a URL e onde `GetCatalogParams` declara `brand` e `page`.

### 2. Faça o TypeScript apontar uma chamada errada

O texto digitado no campo do navegador pode ser `"1"`. O cliente gerado aceita esse valor diretamente? Faça uma previsão, procure `page` no tipo gerado e use a experiência abaixo para localizar a fronteira em que converter o valor.

Crie temporariamente o arquivo abaixo.

**Arquivo `apps/storefront/src/api/catalog-probe.ts`**

```typescript
import { getCatalog } from './generated'

export async function readFirstPage() {
  const result = await getCatalog({ page: 1, q: 'roslyn' })
  if (result.status === 200) return result.data.items.map((item) => item.name)
  return []
}
```

Rode `./m npm run check`. Troque `page: 1` por `page: '1'` e repita. O TypeScript indica que a string não cabe onde o contrato espera um número. Restaure o número e confira que o comando volta a passar. Remova o arquivo temporário ao terminar. A query string da requisição sempre é texto na rede. O tipo do cliente documenta o valor que o chamador deve fornecer para construir aquela URL.

### 3. Separe uma mudança de contrato de uma mudança de implementação

Classifique duas mudanças. A primeira troca a consulta de busca por outra mais rápida e mantém as mesmas respostas. A segunda renomeia `items` para `products`. A mudança interna pode passar pelo mesmo conjunto de testes de contrato. A renomeação altera o schema e as chamadas do frontend que leem o campo. Regenerar o cliente e rodar o compilador ajuda a localizar efeitos dessa segunda mudança antes de subir os serviços juntos.

## Uma promessa que o compilador sozinho deixa passar

Uma pessoa abriu a página de uma xícara que saiu do catálogo. A loja precisa distinguir o aviso “produto indisponível” de uma pane. Se o servidor sabe devolver 404, que evidência disso chega a quem gera o cliente?

Vamos isolar a decisão. Em uma pasta vazia, fora da solução, salve `Produto.cs`. O produto 7 existe. O 8 saiu do catálogo. O programa consulta os metadados da rota e depois conversa com o servidor por HTTP. Assim podemos quebrar uma das promessas mantendo a outra.

O grupo reúne o prefixo comum. `Buscar` declara dois tipos de saída e o compilador impede que você devolva um terceiro tipo por acidente. A resposta de problema pode carregar vários códigos de erro. Por isso a rota declara explicitamente o 404 com `ProducesProblem`. A descrição ajuda a ferramenta que gera o contrato. Quem responde à visita é o código de `Buscar`.

```csharp
#:sdk Microsoft.NET.Sdk.Web
#:property PublishAot=false
using System.Net;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Http.Metadata;

var builder = WebApplication.CreateSlimBuilder(args);
builder.Logging.ClearProviders();
await using var app = builder.Build();
app.Urls.Clear();
app.Urls.Add("http://127.0.0.1:0");
var catalogo = app.MapGroup("/api/catalog");
catalogo.MapGet("/{id:int}", Buscar).WithName("getProduct").ProducesProblem(404);
await app.StartAsync();
var rota = ((IEndpointRouteBuilder)app).DataSources.SelectMany(s => s.Endpoints)
    .Single(e => e.Metadata.GetMetadata<IEndpointNameMetadata>()?.EndpointName == "getProduct");
var codigos = rota.Metadata.GetOrderedMetadata<IProducesResponseTypeMetadata>()
    .Select(t => t.StatusCode).ToHashSet();
if (!codigos.SetEquals([200, 404]))
    throw new InvalidOperationException("Falta declarar o resultado do catálogo");

using var cliente = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
foreach (int id in new[] { 7, 8 })
{
    using var r = await cliente.GetAsync($"/api/catalog/{id}");
    var tipo = r.Content.Headers.ContentType?.MediaType;
    var json = await r.Content.ReadFromJsonAsync<JsonNode>();
    if (id == 7)
    {
        if (r.StatusCode != HttpStatusCode.OK || tipo != "application/json" ||
            !JsonNode.DeepEquals(json, JsonNode.Parse("""{"id":7,"name":"Xícara"}""")))
            throw new InvalidOperationException("Produto incompatível");
    }
    else if (r.StatusCode != HttpStatusCode.NotFound || tipo != "application/problem+json" ||
             json?["status"]?.GetValue<int>() != 404)
        throw new InvalidOperationException("Ausência incompatível");
    Console.WriteLine($"{id} {(int)r.StatusCode} {tipo}");
}
static Results<Ok<Produto>, ProblemHttpResult> Buscar(int id)
{
    if (id == 7) return TypedResults.Ok(new Produto(7, "Xícara"));
    return TypedResults.Problem(statusCode: 404, title: "Produto não encontrado");
}
public record Produto(int Id, string Name);
```

O arquivo usa o [SDK Web em um programa de arquivo único](https://learn.microsoft.com/en-us/dotnet/core/sdk/file-based-apps). A primeira linha escolhe o SDK. A segunda desliga a publicação nativa para este exemplo. Use Bash dentro da pasta do ensaio. O Docker baixa a imagem na primeira vez. Dentro do contêiner, a rede fica restrita ao próprio processo e aos vizinhos daquele mesmo espaço de rede. O servidor escolhe uma porta livre no endereço local. Nenhuma porta é publicada na máquina.

```bash
(
for sdk in 10.0.405 11.0.101; do
  echo "SDK $sdk"
  docker run --rm --init --network none --user "$(id -u):$(id -g)" \
    --memory 600m --cpus=2 -e DOTNET_PROCESSOR_COUNT=2 \
    -e DOTNET_CLI_WORKLOAD_UPDATE_NOTIFY_DISABLE=true -e HOME=/tmp -e DOTNET_NOLOGO=1 \
    -v "$PWD:/lab:ro" -w /lab "mcr.microsoft.com/dotnet/sdk:$sdk" \
    bash -ec 'mkdir /tmp/app; cp Produto.cs /tmp/app; cd /tmp/app; exec dotnet run --file Produto.cs' || exit "$?"
done
)
```

O contêiner copia o arquivo para compilar em uma pasta gravável. `--init` dá a um processo auxiliar a responsabilidade de recolher os processos filhos que terminam. Os parênteses isolam o laço. Uma falha interrompe o ensaio e devolve seu código sem fechar o terminal. Se quiser repetir, salve esse bloco em `comparar.sh` e execute `bash comparar.sh`. Continuamos usando o SDK fixado da solução no restante do livro.

Procure `7 200 application/json` e `8 404 application/problem+json`. Retire apenas `.ProducesProblem(404)` e repita. A verificação dos códigos interrompe a execução antes de consultar a xícara. Reponha a declaração. Agora altere **só** `statusCode: 404` para `statusCode: 400`. Os metadados continuam prometendo o mesmo par. Desta vez a consulta falha com “Ausência incompatível”. Restaure o 404 e repita nos dois SDKs.

Esse ensaio verifica metadados e respostas. Ainda precisamos gerar o OpenAPI e compilar o cliente da loja. Um transformador do documento ou uma opção do gerador pode mudar o arquivo final sem mudar o servidor. É por isso que guardamos as duas provas. Confira como o ASP.NET Core trata [resultados tipados de Minimal APIs](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/minimal-apis/responses?view=aspnetcore-10.0).

Volte ao terminal na raiz da solução antes de continuar.

## Confira e guarde

Guarde `contracts/openapi.json`, `apps/storefront/src/api/generated.ts`, os manifests e os lockfiles. A API e o cliente gerado são o ponto de partida para montar o primeiro HTML da loja no capítulo seguinte.

[Voltar ao capítulo 5](05%20-%20Busca%20filtros%20e%20paginacao.md) · [Sumário](Sum%C3%A1rio.md) · [Próximo capítulo · O catálogo renderizado no servidor](07%20-%20Catalogo%20renderizado%20no%20servidor.md)
