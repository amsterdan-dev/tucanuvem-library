# 4. Abra a primeira entrada HTTP de Meetings

Rui abre a lista de propostas. Não aparece nenhuma. Como ele distingue uma lista vazia de uma página que nem conseguiu perguntar pelos pedidos?

## Mapa do capítulo

- Traduzir a seta da API para Meetings em uma requisição HTTP.
- Definir a fachada e o DTO de leitura no projeto Application.
- Registrar a implementação interna no Autofac e receber o contrato por injeção de dependência.
- Publicar a API em Release e distinguir uma rota ausente de uma falha ao ativar o controller.

## A primeira pergunta que a API responde

Lia quer saber quais propostas já enviou. Começamos pelo caminho que vai responder a essa pergunta. Nesta etapa ainda não há propostas cadastradas. A primeira implementação devolve uma coleção vazia, o que nos permite testar a entrada HTTP, a fachada e a serialização antes de modelar o comportamento da proposta.

No [diagrama de componentes do capítulo 3](03%20-%20Desenhe%20as%20fronteiras%20do%20mon%C3%B3lito%20modular.md#3-c3-o-que-existe-dentro-do-backend), a seta vai da API ao módulo. No ADR de Kamil Grzybek, a **fachada** é a entrada pela qual a API envia uma operação ao módulo. O controller conhece o contrato de Meetings e transforma o resultado em uma resposta HTTP. A configuração do host conhece a implementação para poder montá-la. Assim, quando a consulta passar a ler o PostgreSQL, a chamada HTTP já terá um lugar estável para entrar. [ADR da fachada de módulo](https://github.com/kgrzybek/modular-monolith-with-ddd/blob/91c8ef24b4cb6ef558c95d8267fa07d68c7059f8/docs/architecture-decision-log/0006-create-facade-between-api-and-business-module.md)

## 1. Crie os projetos de Meetings

Use a pasta `mymeetings-livro` criada no [capítulo 1](01%20-%20Da%20proposta%20ao%20primeiro%20ambiente.md) e mantenha os arquivos como ficaram ao concluir o [capítulo 3](03%20-%20Desenhe%20as%20fronteiras%20do%20mon%C3%B3lito%20modular.md). O SDK continua dentro do Docker. O bloco acrescenta Application e Infrastructure à solução existente.

```bash
docker run --rm \
  --user "$(id -u):$(id -g)" \
  --env DOTNET_CLI_HOME=/tmp/mymeetings-dotnet \
  --mount "type=bind,source=$PWD,target=/workspace" \
  --workdir /workspace \
  mcr.microsoft.com/dotnet/sdk:10.0.405 sh -ec '
    application=src/Modules/Meetings/MyMeetings.Meetings.Application
    infrastructure=src/Modules/Meetings/MyMeetings.Meetings.Infrastructure

    dotnet new classlib --name MyMeetings.Meetings.Application \
      --output "$application" --framework net10.0 --no-restore
    dotnet new classlib --name MyMeetings.Meetings.Infrastructure \
      --output "$infrastructure" --framework net10.0 --no-restore
    rm "$application/Class1.cs" "$infrastructure/Class1.cs"

    dotnet sln MyMeetings.slnx add "$application" "$infrastructure"
    dotnet add "$infrastructure" reference "$application"
    dotnet add src/MyMeetings.Api reference "$application" "$infrastructure"

    dotnet add "$infrastructure" package Autofac --version 9.3.5 --no-restore
    dotnet add src/MyMeetings.Api package Autofac.Extensions.DependencyInjection \
      --version 11.0.3 --no-restore

    mkdir -p "$application/Contracts" src/MyMeetings.Api/Modules/Meetings
  '
```

| Projeto | O que pode conhecer nesta etapa |
| --- | --- |
| Meetings.Application | O contrato de leitura de Meetings e os dados que a consulta devolve. |
| Meetings.Infrastructure | O contrato que implementa e o registro do módulo no Autofac. |
| MyMeetings.Api | O contrato que o controller usa e a configuração de infraestrutura que o host carrega. |

A referência de Infrastructure para Application permite implementar o contrato e mantém a direção da dependência em direção ao caso de uso. O registro usa o pacote Autofac no projeto de infraestrutura. A API usa o adaptador que integra o Autofac ao mecanismo de serviços do ASP.NET Core. O projeto de domínio entra quando formos escrever as regras do agregado. [Autofac 9.3.5](https://www.nuget.org/packages/Autofac/9.3.5) · [Integração com ASP.NET Core](https://autofac.readthedocs.io/en/latest/integration/aspnetcore.html)

## 2. Defina o que a fachada oferece

Crie `src/Modules/Meetings/MyMeetings.Meetings.Application/Contracts/MeetingGroupProposalDto.cs`.

```csharp
namespace MyMeetings.Meetings.Application.Contracts;

public sealed record MeetingGroupProposalDto(Guid Id, string Name, string StatusCode);
```

O DTO leva os campos que uma lista precisa mostrar. O identificador permite distinguir duas propostas com o mesmo nome, e o código de estado descreve o que a interface pode informar. Vamos usar esse tipo para transportar dados. Quando escrevermos o agregado, as decisões sobre mudança de estado serão operações do modelo de domínio.

Crie `src/Modules/Meetings/MyMeetings.Meetings.Application/Contracts/IMeetingsModule.cs`.

```csharp
namespace MyMeetings.Meetings.Application.Contracts;

public interface IMeetingsModule
{
    Task<IReadOnlyList<MeetingGroupProposalDto>> GetProposalsAsync(CancellationToken cancellationToken);
}
```

A interface expõe uma operação de leitura e dá nome ao ponto em que entramos no módulo. A assinatura já permite uma consulta assíncrona e carrega o token de cancelamento ao longo da chamada. O MyMeetings de referência usa uma fachada que recebe objetos de comando ou consulta. Começamos com um método para a operação que existe neste capítulo. A separação entre comando e consulta ganhará forma quando Meetings passar a aceitar propostas. [Comunicação entre API e módulos no projeto original](https://github.com/kgrzybek/modular-monolith-with-ddd/blob/91c8ef24b4cb6ef558c95d8267fa07d68c7059f8/README.md#33-api-and-module-communication)

## 3. Implemente e registre a fachada

Crie `src/Modules/Meetings/MyMeetings.Meetings.Infrastructure/MeetingsModule.cs`.

```csharp
using MyMeetings.Meetings.Application.Contracts;

namespace MyMeetings.Meetings.Infrastructure;

internal sealed class MeetingsModule : IMeetingsModule
{
    public Task<IReadOnlyList<MeetingGroupProposalDto>> GetProposalsAsync(
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        return Task.FromResult<IReadOnlyList<MeetingGroupProposalDto>>(
            Array.Empty<MeetingGroupProposalDto>());
    }
}
```

A classe é `internal`, como o tipo que o compilador protegeu no exercício do capítulo 3. O registro da classe ficará no mesmo assembly. Nesta implementação, o resultado já está disponível em memória, então `Task.FromResult` entrega uma tarefa concluída. Antes de retornar, o método verifica se o chamador cancelou a operação. Quando a leitura chegar ao banco, o token poderá acompanhar a operação de I/O.

Crie `src/Modules/Meetings/MyMeetings.Meetings.Infrastructure/MeetingsAutofacModule.cs`.

```csharp
using Autofac;
using MyMeetings.Meetings.Application.Contracts;

namespace MyMeetings.Meetings.Infrastructure;

public sealed class MeetingsAutofacModule : Module
{
    protected override void Load(ContainerBuilder builder)
    {
        builder.RegisterType<MeetingsModule>()
            .As<IMeetingsModule>()
            .InstancePerLifetimeScope();
    }
}
```

Leia o registro da seguinte forma. Quando alguém pedir `IMeetingsModule`, o Autofac deve fornecer uma instância de `MeetingsModule`. `InstancePerLifetimeScope` reutiliza essa instância dentro do mesmo escopo. No caminho HTTP desta aplicação, o ASP.NET Core abre um escopo para cada requisição. Essa escolha permite que dependências ligadas à requisição, como um contexto de dados e uma futura unidade de trabalho, participem do mesmo escopo. [Escopos no Autofac](https://autofac.readthedocs.io/en/latest/lifetime/instance-scope.html#instance-per-lifetime-scope)

O nome `Module` aparece em dois sentidos. Meetings é o módulo de negócio que cuida de propostas e grupos. `MeetingsAutofacModule` é a forma do Autofac de agrupar registros de dependências. Carregamos os registros no mesmo host que já serve os health checks.

## 4. Conecte o contrato à entrada HTTP

Crie `src/MyMeetings.Api/Modules/Meetings/MeetingGroupProposalsController.cs`.

```csharp
using Microsoft.AspNetCore.Mvc;
using MyMeetings.Meetings.Application.Contracts;

namespace MyMeetings.Api.Modules.Meetings;

[ApiController]
[Route("api/meetings/meetingGroupProposals")]
public sealed class MeetingGroupProposalsController(IMeetingsModule meetings) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<MeetingGroupProposalDto>>> Get(
        CancellationToken cancellationToken)
    {
        var proposals = await meetings.GetProposalsAsync(cancellationToken);
        return Ok(proposals);
    }
}
```

O construtor declara a dependência. Quando chega um GET na rota, o ASP.NET Core localiza a action e tenta criar o controller com os serviços do escopo da requisição. O Autofac resolve `IMeetingsModule` pelo registro anterior. O ASP.NET Core fornece o token associado ao cancelamento da requisição. A action chama a fachada, aguarda o resultado e usa `Ok` para devolver HTTP 200 com o corpo serializado em JSON. Nesta etapa, a consulta é só de leitura e devolve o mesmo resultado vazio para qualquer chamada local. O acesso por membro autenticado entra na etapa de identidade. [Controllers em APIs do ASP.NET Core](https://learn.microsoft.com/aspnet/core/web-api/?view=aspnetcore-10.0)

Atualize `src/MyMeetings.Api/Program.cs`. Os health checks e o registro de acesso ao PostgreSQL continuam na configuração do host. Carregue os registros de Meetings antes de `Build` e mapeie as rotas MVC depois.

```csharp
using Autofac;
using Autofac.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using MyMeetings.Api;
using MyMeetings.Meetings.Infrastructure;
using Npgsql;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseServiceProviderFactory(new AutofacServiceProviderFactory());
builder.Host.ConfigureContainer<ContainerBuilder>(container =>
{
    container.RegisterModule<MeetingsAutofacModule>();
});

var connectionString = builder.Configuration.GetConnectionString("MyMeetings")
    ?? throw new InvalidOperationException("Defina a conexão MyMeetings.");

builder.Services.AddSingleton(_ => NpgsqlDataSource.Create(connectionString));
builder.Services.AddHealthChecks()
    .AddCheck<DatabaseReadinessCheck>("database", timeout: TimeSpan.FromSeconds(3));
builder.Services.AddControllers();

var app = builder.Build();

app.MapHealthChecks("/health/live", new HealthCheckOptions
{
    Predicate = _ => false,
});
app.MapHealthChecks("/health/ready");
app.MapControllers();

app.Run();
```

O `Program.cs` é a *composition root*. Nele, escolhemos quem resolve dependências e quais registros o host usa. O adaptador preserva os registros de `builder.Services` ao montar o provedor do Autofac. `AddControllers` registra os serviços do MVC, e `MapControllers` disponibiliza os endpoints descritos pelos atributos. Esses papéis são independentes. O exercício final mantém o mapeamento da rota e retira só o registro de Meetings para mostrar a diferença. [Autofac com Generic Host](https://autofac.readthedocs.io/en/latest/integration/aspnetcore.html)

## 5. Inclua os projetos no build do Docker

No `Dockerfile` da raiz, acrescente as duas linhas `COPY` dos projetos de Meetings imediatamente antes da linha de restore. A seção deve ficar assim.

```dockerfile
COPY global.json MyMeetings.slnx ./
COPY src/MyMeetings.Api/MyMeetings.Api.csproj src/MyMeetings.Api/
COPY src/MyMeetings.DatabaseMigrator/MyMeetings.DatabaseMigrator.csproj src/MyMeetings.DatabaseMigrator/
COPY src/Modules/Meetings/MyMeetings.Meetings.Application/MyMeetings.Meetings.Application.csproj src/Modules/Meetings/MyMeetings.Meetings.Application/
COPY src/Modules/Meetings/MyMeetings.Meetings.Infrastructure/MyMeetings.Meetings.Infrastructure.csproj src/Modules/Meetings/MyMeetings.Meetings.Infrastructure/
RUN dotnet restore MyMeetings.slnx -p:NuGetAuditMode=all
```

A solução e seus projetos já estarão dentro da imagem quando o SDK resolver as dependências. Isso preserva a estratégia do capítulo 1. Editar um `.cs` depois do restore permite reaproveitar essa camada, e editar uma referência de projeto faz o Docker refazê-la. O Compose continua publicando o backend em Release com o mesmo serviço PostgreSQL.

## Três telas que parecem vazias

Uma pessoa anotou `200 []`, outra `404` e outra `500`. Cubra o próximo parágrafo. Em qual caso sabemos que o programa conseguiu devolver uma coleção? Em qual deles você procuraria primeiro o caminho digitado?

O primeiro resultado já contém uma coleção. Ela tem zero elementos. No segundo ensaio alteramos o endereço e nenhuma rota casou com ele. No terceiro, mantivemos o endereço correto e retiramos o registro da fachada. O servidor encontrou a ação, mas não conseguiu montar o objeto que a executa. Procure no log o nome de `IMeetingsModule` e restaure o registro. O corpo da ação pode nem ter começado.

Um `500` isolado não identifica uma dependência ausente. Foi a combinação entre o caminho mantido, a única mudança feita e a mensagem no log que localizou a falha.

## Exercícios

### Exercício 1 · Cruze a fronteira da API até Meetings

Na raiz do projeto, suba o Compose e use o mesmo terminal para os dois primeiros exercícios.

```bash
export BASE_URL="http://127.0.0.1:${MYMEETINGS_HTTP_PORT:-5084}"
export PROPOSTAS="$BASE_URL/api/meetings/meetingGroupProposals"

docker compose up -d --build

PRONTA="$(./m curl -fsS --retry 12 --retry-all-errors --retry-delay 1 \
  --max-time 5 "$BASE_URL/health/ready")"
(
  set -e
  trap 'echo "Confira o resultado e a etapa anterior." >&2' ERR
  test "$PRONTA" = Healthy
)

CORPO="$(./m curl -fsS "$PROPOSTAS")"
RESULTADO="$(./m curl -sS -o /dev/null -w '%{http_code} %{content_type}' "$PROPOSTAS")"
(
  set -e
  trap 'echo "Confira o resultado e a etapa anterior." >&2' ERR
  test "$CORPO" = '[]'
  [[ "$RESULTADO" == "200 application/json"* ]]
  printf '%s\n%s\n' "$RESULTADO" "$CORPO"
)
```

O resultado esperado é HTTP 200, conteúdo JSON e `[]`. Qual trecho responde pela lista e qual responde pelo status? A fachada devolve os dados, e o controller escolhe `Ok`.

### Exercício 2 · Reconheça o limite do roteamento

```bash
ROTA_AUSENTE="$(./m curl -sS -o /dev/null -w '%{http_code}' "$BASE_URL/api/meetings/rota-ausente")"
METODO_AUSENTE="$(./m curl -sS -o /dev/null -w '%{http_code}' -X POST "$PROPOSTAS")"

(
  set -e
  trap 'echo "Confira o resultado e a etapa anterior." >&2' ERR
  test "$ROTA_AUSENTE" = 404
  test "$METODO_AUSENTE" = 405
  printf 'Rota ausente %s\nMétodo ausente %s\n' "$ROTA_AUSENTE" "$METODO_AUSENTE"
)
```

O `404` diz que aquele endereço não está mapeado. O `405` diz que a rota de propostas existe e, nesta etapa, aceita GET. A experiência ajuda a localizar um erro antes de investigar a lógica de Meetings.

### Exercício 3 · Retire só o registro em uma cópia descartável

Na raiz da solução, faça o teste em uma cópia temporária, com outro projeto Compose e uma porta local escolhida pelo Docker. O bloco preserva as permissões dos arquivos ao copiar a solução, pois o migrador roda com um usuário próprio dentro do container. Ele deixa `AddControllers`, `MapControllers` e o controller na cópia e retira só a linha que carrega os registros de Meetings. Ao sair, o ambiente temporário e seu volume são removidos.

```bash
(
  set -euo pipefail
  trap 'echo "Confira a ativação do controller." >&2' ERR
  umask 077

  LAB="$(mktemp -d)"
  trap 'rm -rf -- "$LAB"' EXIT
  # A cópia precisa de ./m para chamar curl e de scripts/local-key.sh ao carregar ./m.
  cp -pR .dockerignore .env global.json MyMeetings.slnx Dockerfile compose.yaml src m scripts "$LAB/"
  cd "$LAB"

  export COMPOSE_PROJECT_NAME="mymeetings-sem-fachada-$(basename "$LAB" | tr '[:upper:]' '[:lower:]' | tr -cd '[:alnum:]')"
  export MYMEETINGS_HTTP_PORT=0

  cleanup() {
    local resultado=$?
    if [ "$resultado" -ne 0 ]; then
      docker compose logs --no-color --tail 20 migrator api >&2 || true
    fi
    docker compose down --volumes >/dev/null 2>&1 || true
    cd /
    rm -rf -- "$LAB"
  }
  trap cleanup EXIT

  ARQUIVO=src/MyMeetings.Api/Program.cs
  grep -Fq 'container.RegisterModule<MeetingsAutofacModule>();' "$ARQUIVO"
  sed '/container.RegisterModule<MeetingsAutofacModule>();/d' "$ARQUIVO" > "$ARQUIVO.tmp"
  mv "$ARQUIVO.tmp" "$ARQUIVO"

  docker compose up -d --build
  TESTE_URL="http://$(docker compose port api 8080)"
  VIVA="$(./m curl -fsS --retry 12 --retry-all-errors --retry-delay 1 \
    --max-time 5 "$TESTE_URL/health/live")"
  test "$VIVA" = Healthy

  STATUS="$(./m curl -sS -o /dev/null -w '%{http_code}' \
    "$TESTE_URL/api/meetings/meetingGroupProposals")"
  test "$STATUS" = 500

  docker compose logs --no-color api > ativacao.log
  grep -F 'Unable to resolve service for type' ativacao.log | grep -F IMeetingsModule
  printf 'Falha de ativação confirmada com HTTP %s\n' "$STATUS"
)

(
  set -e
  trap 'echo "Confira o resultado e a etapa anterior." >&2' ERR
  test "$(./m curl -fsS "$PROPOSTAS")" = '[]'
)
```

O processo da cópia continua respondendo ao teste de vida. A rota de Meetings retorna `500` porque o ASP.NET Core a encontrou e falhou ao criar o controller. O log identifica o contrato `IMeetingsModule` como a dependência que não pôde ser resolvida. O último teste volta à API do exercício 1 e confirma que a configuração válida ainda responde com a lista vazia.

## Uma rota nova exige outro controller?

A tela de propostas precisa mostrar o nome do grupo e se ele aguarda decisão. Suponha que você queira escrever essa consulta com uma Minimal API. Se o endereço e o conteúdo mudarem juntos, uma falha da tela vai deixar a equipe em dúvida. Vamos comparar o conteúdo primeiro.

Crie uma pasta vazia fora da solução e salve `Propostas.cs`. Usaremos um servidor com duas portas de entrada no mesmo endereço. Os prefixos `/mvc` e `/nova` servem para escolher uma delas no ensaio. Ambas pedem a lista ao mesmo serviço e encaminham o sinal de cancelamento da requisição. Um controlador recebe o serviço no construtor. A outra rota recebe o serviço diretamente como argumento da função.

Reduzimos o módulo a uma interface de leitura. Um número identifica a proposta de exemplo. Assim fica fácil reconhecer os dados que chegam à tela. O contrato real de Meetings continua sendo o das aulas. Não copie este modelo reduzido para o agregado.

```csharp
#:sdk Microsoft.NET.Sdk.Web
#:property PublishAot=false
using System.Net;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Mvc;

var builder = WebApplication.CreateBuilder(args);
builder.Logging.ClearProviders();
builder.Services.AddScoped<IPropostas, Lista>();
builder.Services.AddControllers();
await using var app = builder.Build();
app.Urls.Clear();
app.Urls.Add("http://127.0.0.1:0");
app.MapControllers();
var grupo = app.MapGroup("/nova/api/meetings");
grupo.MapGet("/meetingGroupProposals", async (IPropostas modulo, CancellationToken ct) =>
{
    var dados = await modulo.Ler(ct);
    return TypedResults.Ok(dados);
});
await app.StartAsync();
using var cliente = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
var esperado = JsonNode.Parse("""[{"id":7,"name":"Leitura","statusCode":"Waiting"}]""");
foreach (string prefixo in new[] { "/mvc", "/nova" })
{
    using var resposta = await cliente.GetAsync(prefixo + "/api/meetings/meetingGroupProposals");
    var corpo = await resposta.Content.ReadFromJsonAsync<JsonNode>();
    if (resposta.StatusCode != HttpStatusCode.OK ||
        resposta.Content.Headers.ContentType?.MediaType != "application/json" ||
        !JsonNode.DeepEquals(corpo, esperado))
        throw new InvalidOperationException("Quebra de contrato em " + prefixo);
    Console.WriteLine($"{prefixo} 200, uma proposta conferida");
}

public record Proposta(int Id, string Name, string StatusCode);
public interface IPropostas { Task<Proposta[]> Ler(CancellationToken ct); }
public sealed class Lista : IPropostas
{
    public Task<Proposta[]> Ler(CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        return Task.FromResult<Proposta[]>([new(7, "Leitura", "Waiting")]);
    }
}
[ApiController]
[Route("mvc/api/meetings/meetingGroupProposals")]
public sealed class ListaController(IPropostas modulo) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<Proposta[]>> Get(CancellationToken ct)
        => Ok(await modulo.Ler(ct));
}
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
    bash -ec 'mkdir /tmp/app; cp Propostas.cs /tmp/app; cd /tmp/app; exec dotnet run --file Propostas.cs' || exit "$?"
done
)
```

O contêiner copia o arquivo para compilar em uma pasta gravável. `--init` dá a um processo auxiliar a responsabilidade de recolher os processos filhos que terminam. Os parênteses isolam o laço. Uma falha interrompe o ensaio e devolve seu código sem fechar o terminal. Se quiser repetir, salve esse bloco em `comparar.sh` e execute `bash comparar.sh`. Continuamos usando o SDK fixado da solução no restante do livro.

Procure `/mvc 200, uma proposta conferida` e `/nova 200, uma proposta conferida`. Troque `TypedResults.Ok(dados)` por `TypedResults.Ok(dados.Take(0))`. O servidor ainda responde 200 nas duas rotas. A tela nova perderia a proposta. O programa acusa “Quebra de contrato em /nova” porque compara o JSON com o que a tela espera, inclusive os nomes dos campos. Restaure a linha e repita nos dois SDKs.

Para uma [API HTTP nova](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/apis?view=aspnetcore-11.0), a Microsoft recomenda começar por Minimal APIs. Neste estudo mantemos o controller para acompanhar a estrutura da referência e localizar falhas de ativação como a que acabamos de provocar. Se o serviço depender de filtros de ação ou de negociação de conteúdo do MVC, inclua esses comportamentos na comparação antes de trocar. Um exemplo feliz com uma proposta ainda deixa de fora autorização, paginação e falhas do módulo.

Volte ao terminal na raiz da solução antes de continuar.

Ao terminar, use `docker compose down` para encerrar o ambiente principal. Guarde o projeto. No [próximo capítulo](05%20-%20Modele%20a%20proposta%20como%20um%20agregado.md) vamos modelar a proposta que aparecerá nessa lista.
