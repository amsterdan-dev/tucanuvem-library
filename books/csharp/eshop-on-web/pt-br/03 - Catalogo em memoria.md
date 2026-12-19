# 3. Catálogo em memória e a primeira regra de estoque

## Mapa do capítulo

- Definir o que o catálogo deve responder e o que significa poder reservar uma unidade.
- Colocar a regra no domínio e direcionar as dependências para dentro, como na Clean Architecture.
- Testar os limites de estoque com xUnit v3 dentro do Docker.
- Ligar a primeira fatia de negócio ao HTTP com dados em memória e observar o JSON.
- Identificar o que muda quando a API passa a alterar estoque ou atender a partir de mais de uma instância.

## Separe as perguntas que o sistema precisa responder

Ana abre o catálogo e vê a caneca que quer comprar. Bruno chega à mesma página. Para os dois, a API pode mostrar o nome da caneca, o preço e quantas unidades havia disponíveis no momento da consulta. No checkout, a pergunta será outra. Dada a quantidade pedida e o estado atual da caneca, a loja pode aceitar uma reserva?

Um produto ativo pode aparecer no catálogo mesmo quando está esgotado. Mostrar o produto ajuda o cliente que quer saber seu preço ou voltar em outro dia. Um produto inativo pode ser retirado da vitrine por uma decisão administrativa e ficar indisponível para reserva mesmo com saldo. São duas decisões sobre o mesmo produto. Uma é sobre **visibilidade**. A outra é sobre **elegibilidade para reserva**. Vamos implementar a regra de reserva no domínio e manter a listagem inicial simples. Em um exercício, você decide o que a vitrine deve expor.

O primeiro catálogo terá dois produtos e uma rota de consulta. O array em memória permite observar juntos o modelo, o teste e a resposta HTTP sem configurar persistência. Uma API que atende só com dados de exemplo já deixa a equipe discutir o que a vitrine precisa receber e testar as regras isoladamente. O limite aparece quando o estado precisa sobreviver a um restart ou ser compartilhado entre instâncias. Quando chegarmos ao PostgreSQL, saberemos quais responsabilidades precisam de armazenamento e o que continua sendo regra do domínio.

Parta da pasta dos capítulos 1 e 2, com os exercícios temporários desfeitos. O NuGet vai gerar os arquivos de versões das dependências durante a montagem.

## Escreva a regra no projeto de domínio

Crie as pastas a partir da raiz da loja.

```bash
mkdir -p src/Shop.Domain/Catalog tests/Shop.Tests
```

**Arquivo `src/Shop.Domain/Shop.Domain.csproj`**

```xml
<Project Sdk="Microsoft.NET.Sdk" />
```

Essa biblioteca usa `net10.0` herdado de `Directory.Build.props`. O SDK de bibliotecas dá acesso à linguagem e aos tipos da plataforma. O projeto de domínio pode compilar sem uma referência ao ASP.NET Core ou a um driver de banco. É a primeira fronteira de Clean Architecture que o compilador consegue verificar. A API pode chamar o domínio. Se o domínio tentasse usar um tipo da API, faltaria a referência no outro sentido.

**Arquivo `src/Shop.Domain/Catalog/Product.cs`**

```csharp
namespace Shop.Domain.Catalog;

public sealed class Product
{
    public int Id { get; init; }
    public required string Name { get; set; }
    public required string Description { get; set; }
    public required string Category { get; set; }
    public required string Brand { get; set; }
    public required string Image { get; set; }
    public decimal Price { get; set; }
    public int Available { get; set; }
    public bool Active { get; set; } = true;
    public Guid Revision { get; set; } = Guid.NewGuid();

    public bool CanReserve(int quantity) => Active && quantity > 0 && quantity <= Available;
}
```

`Product` agrupa a identidade, os dados que descrevem o produto, o preço e o estado usado pela regra. `sealed` impede a criação de subclasses. Assim, a regra fica fácil de localizar enquanto só há uma forma de representar um produto. Veja o que cada escolha resolve.

| Propriedade | Decisão nesta etapa |
| --- | --- |
| `Id` | O produto tem uma identidade inteira. `init` permite defini-la na criação e impede uma atribuição comum depois. Trocar o nome ou o preço mantém a identidade. |
| `Name`, `Description`, `Category`, `Brand`, `Image` | `required` faz o compilador exigir a atribuição na inicialização do objeto. Uma string vazia ainda pode ser informada. Validação de texto e gerenciamento das imagens exigiriam suas próprias decisões. |
| `Price` | `decimal` representa preços como `8.50m` sem a aproximação binária típica de `double` para valores como `0.1`. Moeda e arredondamento de uma compra continuam sendo decisões de negócio. |
| `Available` | O saldo é contado em unidades inteiras. Como a propriedade tem setter público, o modelo inicial permite atribuir valores diretamente. Proteger cada alteração de saldo será responsabilidade da operação que o modifica. |
| `Active` | Um produto começa ativo. Desativá-lo impede que `CanReserve` aceite uma quantidade, mesmo com saldo. |
| `Revision` | Cada instância nasce com um `Guid`. Mais adiante a revisão poderá distinguir versões do estado. Aqui só geramos o identificador inicial. Nenhuma comparação de versões ou atualização concorrente acontece ainda. |

Leia `CanReserve` da esquerda para a direita. O `&&` exige que as três condições sejam verdadeiras. O C# pode parar assim que encontrar a primeira que falha. O limite é `<=` porque reservar exatamente o que está disponível é um caso válido. A variável `quantity` expressa o que o cliente pede. `Available` expressa o que o produto tem. A regra compara os dois valores quando é chamada. [Operadores lógicos no C#](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/operators/boolean-logical-operators)

| Produto ativo? | Unidades disponíveis | Quantidade pedida | `CanReserve` |
| --- | ---: | ---: | --- |
| Sim | 1 | 1 | `true` |
| Sim | 1 | 2 | `false` |
| Sim | 1 | 0 | `false` |
| Sim | 1 | -1 | `false` |
| Sim | 0 | 1 | `false` |
| Não | 1 | 1 | `false` |

O nome `CanReserve` indica uma consulta. Ela lê o estado atual e devolve um `bool`. Se Ana e Bruno lerem a última unidade antes que alguém altere o saldo, os dois podem receber `true`. Na operação de checkout, a verificação e o registro da reserva terão de ser coordenados no armazenamento. O teste deste capítulo ensina a regra de elegibilidade. Um teste futuro deve verificar a disputa real e o saldo depois que as operações terminarem.

Essa distinção vale para qualquer sistema que consuma um recurso. Numa agenda, perguntar «a sala está livre?» ajuda a montar a interface. Reservar a sala exige uma operação que leve em conta outras confirmações. Dar a cada operação um nome que diga se ela consulta ou altera ajuda quem lê o código a saber o que pode acontecer ao chamá-la.

## Crie o teste antes de ligar a rota

**Arquivo `tests/Shop.Tests/ProductTests.cs`**

```csharp
using Shop.Domain.Catalog;
using Xunit;

namespace Shop.Tests;

public sealed class ProductTests
{
    [Fact]
    public void OnlyAnActiveProductWithEnoughStockCanBeReserved()
    {
        var product = new Product
        {
            Name = "Caneca", Description = "Caneca", Category = "Caneca", Brand = ".NET",
            Image = "/catalog/2.png", Available = 1, Price = 8.50m
        };

        Assert.True(product.CanReserve(1));
        Assert.False(product.CanReserve(2));
        Assert.False(product.CanReserve(0));
        product.Active = false;
        Assert.False(product.CanReserve(1));
    }
}
```

`[Fact]` marca um método que o xUnit executa como teste. Montamos uma caneca com uma unidade e observamos o retorno para quantidades diferentes. A última afirmação mantém o saldo e muda apenas o estado para inativo. Isso isola a condição que queremos verificar. As afirmações tornam a regra verificável sem iniciar o Kestrel ou montar dados de um banco. [Primeiros testes com xUnit v3](https://xunit.net/docs/getting-started/v3/getting-started)

**Arquivo `tests/Shop.Tests/Shop.Tests.csproj`**

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup><OutputType>Exe</OutputType></PropertyGroup>
  <ItemGroup>
    <ProjectReference Include="../../src/Shop.Domain/Shop.Domain.csproj" />
    <PackageReference Include="Microsoft.NET.Test.Sdk" />
    <PackageReference Include="xunit.v3" />
    <PackageReference Include="xunit.runner.visualstudio" PrivateAssets="all" />
  </ItemGroup>
</Project>
```

O projeto de testes referencia o domínio diretamente. `xunit.v3` fornece os atributos e as afirmações. O projeto xUnit v3 produz um executável. `Microsoft.NET.Test.Sdk` e o adaptador `xunit.runner.visualstudio` permitem descobrir e rodar esses testes pelo `dotnet test` com VSTest. O nome do adaptador também se aplica à linha de comando. `PrivateAssets="all"` mantém os assets desse adaptador privados ao projeto que o declara. [Testes com o .NET CLI](https://learn.microsoft.com/en-us/dotnet/core/tools/dotnet-test-vstest)

**Arquivo `Directory.Packages.props`**

```xml
<Project>
  <PropertyGroup>
    <ManagePackageVersionsCentrally>true</ManagePackageVersionsCentrally>
  </PropertyGroup>
  <ItemGroup>
    <PackageVersion Include="Microsoft.NET.Test.Sdk" Version="18.13.0" />
    <PackageVersion Include="xunit.v3" Version="3.2.2" />
    <PackageVersion Include="xunit.runner.visualstudio" Version="3.1.5" />
  </ItemGroup>
</Project>
```

O `.csproj` declara quais pacotes o projeto usa. `Directory.Packages.props` declara suas versões para a solução. O manifesto deste capítulo contém somente os três que usamos agora e produz o mesmo grafo de dependências. No capítulo anterior, vimos como o modo bloqueado acusa uma referência sem atualização do lockfile. Aqui vamos gerar o lockfile porque estamos acrescentando dependências de propósito. [Gerenciamento central de pacotes NuGet](https://learn.microsoft.com/en-us/nuget/consume-packages/central-package-management)

Comece com o comando inteiro. O primeiro argumento depois do nome da imagem é o programa, `dotnet`. Tudo o que vem depois é uma instrução para ele.

```bash
mkdir -p .local/nuget
docker run --rm --user "$(id -u):$(id -g)" -v "$PWD:/workspace" -w /workspace \
  -e DOTNET_CLI_HOME=/tmp -e NUGET_PACKAGES=/workspace/.local/nuget \
  mcr.microsoft.com/dotnet/sdk:10.0.405 dotnet restore tests/Shop.Tests --force-evaluate
```

Insira este ramo **imediatamente antes de `*)`** em `m`. Vamos repetir essa convenção a cada novo ramo. O comando `shell` abre Bash no mesmo ambiente, inclusive para experimentar ferramentas que ainda não têm atalho.

```bash
# Balcão · comando
  dotnet|shell)
    mkdir -p .local/nuget
    tty=(-i)
    if [[ -t 0 && -t 1 ]]; then tty+=(-t); fi
    if [[ $cmd == shell ]]; then cmd=bash; fi
    exec docker run "${work[@]}" "${tty[@]}" -e HOME=/tmp -e DOTNET_CLI_HOME=/tmp \
      -e NUGET_PACKAGES=/workspace/.local/nuget "$sdk" "$cmd" "$@" ;;
```

Experimente `./m dotnet --version` e `./m shell`. Dentro do shell, execute `dotnet --version` e saia com `exit`. Agora rode `./m dotnet test tests/Shop.Tests --no-restore`. O atalho aceita também a forma livre `./m dotnet restore tests/Shop.Tests --force-evaluate`.

Desta vez queremos que os lockfiles escritos no container sobrevivam ao comando. O **bind mount** disponibiliza a pasta da loja em `/workspace`, com acesso de escrita para os resultados do build. `--user` usa seu UID e GID para que, num Docker local em Linux, os arquivos fiquem editáveis pela mesma conta. `DOTNET_CLI_HOME` aponta para uma pasta gravável do container. O cache `.local/nuget` fica na pasta local e é ignorado pelo contexto de build devido ao `.dockerignore` do capítulo 1. O primeiro restore precisa acessar o feed NuGet para baixar os pacotes. Ao versionar um projeto, guarde os `packages.lock.json` junto com o código e mantenha `.local`, `bin` e `obj` fora do Git. [Bind mounts no Docker](https://docs.docker.com/engine/storage/bind-mounts/)

O resultado esperado é um teste aprovado. O `restore` também gera lockfiles para a biblioteca e para os testes. A API do capítulo anterior permanece disponível para ser compilada separadamente. Assim já conseguimos provar a regra e inspecionar seus casos de fronteira antes de definir o contrato HTTP do catálogo.

## Como o cliente vai consultar o catálogo?

Atualize o projeto da API para referenciar a nova biblioteca.

**Arquivo `src/Shop.Api/Shop.Api.csproj`**

```xml
<Project Sdk="Microsoft.NET.Sdk.Web">
  <ItemGroup><ProjectReference Include="../Shop.Domain/Shop.Domain.csproj" /></ItemGroup>
</Project>
```

**Arquivo `Shop.slnx`**

```xml
<Solution>
  <Project Path="src/Shop.Api/Shop.Api.csproj" />
  <Project Path="src/Shop.Domain/Shop.Domain.csproj" />
  <Project Path="tests/Shop.Tests/Shop.Tests.csproj" />
</Solution>
```

A solução reúne os projetos para os comandos executados na raiz. É o `ProjectReference` que diz ao compilador que a API e os testes usam `Shop.Domain`. Ambos dependem das regras, e o domínio pode ser carregado em um teste ou numa aplicação diferente porque sua direção de dependência continua a mesma. O nome `Catalog` também localiza a responsabilidade antes de termos um conjunto grande de módulos.

**Arquivo `src/Shop.Api/Program.cs`**

```csharp
using Shop.Domain.Catalog;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();
Product[] products =
[
    new() { Id = 1, Name = ".NET Bot Black Sweatshirt", Description = "Moletom", Category = "Moletom",
        Brand = ".NET", Image = "/catalog/1.png", Price = 19.50m, Available = 20 },
    new() { Id = 2, Name = ".NET Black & White Mug", Description = "Caneca", Category = "Caneca",
        Brand = ".NET", Image = "/catalog/2.png", Price = 8.50m, Available = 20 }
];

app.MapGet("/health/live", () => TypedResults.Ok(new { status = "ok" }));
app.MapGet("/api/catalog", () => TypedResults.Ok(products));
app.Run();
```

`Product[]` é um array de tamanho fixo. O inicializador fica no código executado durante o startup. `new()` deduz `Product` pelo tipo dos elementos. A função registrada em `MapGet` captura a variável `products`, de modo que chamadas sucessivas ao handler leem o mesmo array no processo. A aplicação serializa as propriedades públicas dos itens em cada resposta. Um novo processo executa o inicializador outra vez e cria novos GUIDs de revisão.

Nesta etapa a rota retorna os objetos `Product` diretamente. Isso reduz o código necessário para ver a primeira fatia funcionar, mas acopla a resposta pública à forma do domínio. Uma propriedade nova pode acabar no JSON sem que a vitrine precise dela. Um **DTO**, objeto que define os dados transferidos pela API, permite fazer essa seleção explicitamente. Mais adiante teremos consumidores que precisam de um contrato estável. No exercício, você vai experimentar essa mudança com uma projeção simples. [Serialização JSON e nomes de propriedades](https://learn.microsoft.com/en-us/dotnet/standard/serialization/system-text-json/customize-properties)

O projeto da API agora referencia a biblioteca, então regenere o lockfile da solução antes de construir a imagem. O Dockerfile continua usando `--locked-mode` e ignora os arquivos `obj` produzidos na sua pasta. O restore dele usa os lockfiles, os projetos copiados e os caminhos de dentro da imagem.

```bash
./m dotnet restore Shop.slnx --force-evaluate
./m dotnet restore Shop.slnx --locked-mode
./m dotnet test Shop.slnx --no-restore
docker compose up --build -d
./m curl -fsS --retry 15 --retry-all-errors --retry-delay 1 http://127.0.0.1:5214/api/catalog
./m curl -fsS http://127.0.0.1:5214/health/live
```

A primeira requisição recebe um array JSON com os itens `1` e `2`, ambos ativos e com `available` igual a `20`. A caneca tem `price` igual a `8.50`, como número JSON. `revision` será um GUID diferente a cada inicialização. `image` contém um caminho guardado como dado e a publicação de arquivos de imagem ficará para outra etapa. A segunda requisição mantém `{"status":"ok"}`. A consulta funciona em paralelo à rota usada no capítulo anterior.

O que você já pode entregar a quem está construindo a página da loja? A pessoa pode pedir o catálogo pelo endereço, receber os produtos e começar a desenhar a tela. A consulta atravessa a rota, o código que escolhe os produtos e a escrita do JSON. Uma entrega pequena que atravessa as partes necessárias para resolver uma tarefa costuma ser chamada de **fatia vertical**. Quando o PostgreSQL entrar, na próxima aula, repetiremos a consulta para ver se a troca alterou o que a página recebe.

## Exercícios

### 1. Veja o teste reagir ao limite errado

Mude temporariamente `quantity <= Available` para `quantity < Available` em `Product.cs` e rode o comando.

```bash
./m dotnet test tests/Shop.Tests --no-restore
```

O runner deve terminar com uma falha em `Assert.True(product.CanReserve(1))`. A caneca tem uma unidade e a regra alterada exige que a quantidade seja menor que o saldo. Volte para `<=`, rode o mesmo comando e veja o teste passar. A falha demonstra que o teste protege uma decisão do negócio. Quando começar uma regra nova, fazer o teste falhar pelo motivo esperado ajuda a conferir que a evidência que ele produz é a que você queria.

### 2. Transforme a tabela de estoque em casos executáveis

Inclua o método abaixo dentro de `ProductTests`, mantendo o teste inicial. Cada `[InlineData]` é uma execução independente de `[Theory]`. `expected` vem da regra que queremos preservar, enquanto o resultado real vem de `CanReserve`.

```csharp
    [Theory]
    [InlineData(true, 1, 1, true)]
    [InlineData(true, 1, 2, false)]
    [InlineData(true, 1, 0, false)]
    [InlineData(true, 1, -1, false)]
    [InlineData(true, 0, 1, false)]
    [InlineData(false, 1, 1, false)]
    public void CanReserveChecksStateAndQuantity(bool active, int available, int quantity, bool expected)
    {
        var product = new Product
        {
            Name = "Caneca", Description = "Caneca", Category = "Caneca", Brand = ".NET",
            Image = "/catalog/2.png", Active = active, Available = available, Price = 8.50m
        };

        Assert.Equal(expected, product.CanReserve(quantity));
        Assert.Equal(available, product.Available);
        Assert.Equal(expected, product.CanReserve(quantity));
        Assert.Equal(available, product.Available);
    }
```

```bash
./m dotnet test tests/Shop.Tests --no-restore
```

Guarde esses seis exemplos além do primeiro teste. A partir daqui sua suíte começa com sete casos. Siga a linha em que há uma caneca e pedimos uma. As duas consultas precisam responder `true` e deixar o saldo em um. Se a primeira consulta separasse a caneca, a segunda negaria o pedido da própria pessoa que acabou de perguntar por ela. O teste também detecta um método que responda corretamente uma vez e altere o saldo em silêncio.

### 3. Expresse no HTTP a regra de visibilidade

Mantenha o estoque da primeira entrada em zero e desative a segunda. Troque a linha `app.MapGet("/api/catalog", ...)` em `Program.cs` pelo trecho abaixo. Deixe a rota de saúde e `app.Run()` em seus lugares.

```csharp
products[0].Available = 0;
products[1].Active = false;

app.MapGet("/api/catalog", () => TypedResults.Ok(
    products
        .Where(product => product.Active)
        .Select(product => new { product.Id, product.Name, product.Price, product.Available })
        .ToArray()));
```

`Where` escolhe quais produtos aparecem. `Select` escolhe quais campos cada item oferece ao cliente. `ToArray()` materializa a consulta, executada a cada requisição dentro da função. Montar uma projeção permite distinguir o estado interno da informação que damos a quem consulta. O produto ativo pode ser exibido com `available: 0` e continua indisponível para reserva pela regra do domínio.

```bash
docker compose up --build -d
./m curl -fsS --retry 15 --retry-all-errors --retry-delay 1 http://127.0.0.1:5214/api/catalog
./m curl -fsS http://127.0.0.1:5214/health/live
```

Deve aparecer somente o produto `1`, com as propriedades `id`, `name`, `price` e `available`, sendo `available` igual a `0`. A caneca inativa deixa de aparecer e a saúde continua respondendo. Antes de seguir, volte ao `Program.cs` do capítulo com a listagem de dois produtos. A projeção foi um experimento para tornar visível a diferença entre política de listagem e regra de reserva.

### 4. Esboce a operação que protege a última unidade

Desenhe uma sequência com Ana e Bruno consultando a mesma caneca. Cada um vê uma unidade, ambos pedem uma e a loja só pode aceitar uma reserva. Escreva em que ponto a decisão deve ser feita e qual resultado você verificaria.

Uma resposta possível é aceitar a reserva apenas quando o armazenamento registrar a baixa condicionada ao saldo e o registro da reserva na mesma transação. O teste dispararia as duas tentativas e verificaria quantas reservas foram gravadas e qual saldo sobrou. O mesmo desenho serve para limitar vagas num evento ou impedir dois agendamentos confirmados para a mesma sala. O domínio expressa a regra, e a fronteira de escrita precisa mantê-la verdadeira mesmo quando duas operações chegam juntas.

## Confira e guarde

Suba novamente sua versão com os exercícios temporários desfeitos, confira os dois produtos e encerre o laboratório.

```bash
docker compose up --build -d
./m curl -fsS --retry 15 --retry-all-errors --retry-delay 1 http://127.0.0.1:5214/api/catalog
docker compose down
```

Você agora consegue localizar a regra de estoque, explicar por que um produto pode aparecer indisponível e mostrar como a API recebe seus dados do catálogo em memória. No próximo capítulo vamos introduzir o PostgreSQL e observar o que precisa permanecer quando a aplicação reinicia.

[Voltar ao capítulo 2](02%20-%20Do%20codigo%20ao%20container.md) · [Sumário](Sum%C3%A1rio.md) · [Próximo capítulo · Catálogo no PostgreSQL](04%20-%20Catalogo%20no%20PostgreSQL.md)
