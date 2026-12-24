# 6. Separe escrita e leitura com CQRS

Lia anotou o número que apareceu ao enviar a proposta. Ela quer conferir o que escreveu. Como procurar o pedido certo se outra pessoa escolheu o mesmo nome?

## Mapa do capítulo

- Distinguir a intenção de propor um grupo da consulta que alimenta a lista.
- Ligar o comando ao agregado e devolver um recibo com o ID da proposta.
- Projetar a lista de propostas de um membro em DTOs.
- Montar os handlers no Autofac e verificar as duas operações HTTP em Release no Docker.

## Lia envia e depois consulta

Lia preenche a proposta do grupo de arquitetura e clica em enviar. O sistema precisa decidir se pode registrar o pedido, criar a proposta no estado inicial e informar que recebeu a solicitação. Quando Lia volta para ver suas propostas, a pergunta mudou. Ela precisa de uma lista para a tela, com o nome e a situação de cada proposta.

No [capítulo 5](05%20-%20Modele%20a%20proposta%20como%20um%20agregado.md), o agregado já ganhou identidade, localização e regras de transição. Neste capítulo, Application ganha dois casos de uso. O **comando** expressa a intenção de criar uma proposta. A **consulta** lê dados e os devolve no formato que a tela precisa. **CQRS** significa *Command Query Responsibility Segregation*. A separação vai aparecer nos tipos, nos handlers e nos contratos de armazenamento. Os dois caminhos podem usar o mesmo armazenamento. [CQRS no Azure Architecture Center](https://learn.microsoft.com/azure/architecture/patterns/cqrs) · [ADR sobre CQRS no MyMeetings](https://github.com/kgrzybek/modular-monolith-with-ddd/blob/91c8ef24b4cb6ef558c95d8267fa07d68c7059f8/docs/architecture-decision-log/0007-use-cqrs-architectural-style.md)

![Diagrama original de CQRS. Um handler de leitura retorna dados à interface. Um handler de escrita usa o domínio e um repositório para mudar o estado. Os caminhos chegam à mesma base.](imagens/cqrs.jpg)

*Figura 1. Processamento de comandos e consultas no MyMeetings. Kamil Grzybek, licença MIT.*

Siga o lado direito da figura. A escrita usa o agregado para criar uma proposta válida. O lado esquerdo monta uma resposta para a tela. Na referência, a escrita usa EF Core e a leitura usa Dapper. Nesta etapa, os dois caminhos usam uma implementação em memória para podermos acompanhar a separação com poucos arquivos. O PostgreSQL do Compose já está disponível. Mais adiante, ele vai guardar propostas e mensagens.

## 1. Defina as duas operações na fachada

Na raiz de `mymeetings-livro`, rode o bloco em Bash. Agora Application precisa conhecer Domain para chamar a fábrica da proposta.

```bash
docker run --rm \
  --user "$(id -u):$(id -g)" \
  --env DOTNET_CLI_HOME=/tmp/mymeetings-dotnet \
  --mount "type=bind,source=$PWD,target=/workspace" \
  --workdir /workspace \
  mcr.microsoft.com/dotnet/sdk:10.0.405 sh -ec '
    dotnet add src/Modules/Meetings/MyMeetings.Meetings.Application \
      reference src/Modules/Meetings/MyMeetings.Meetings.Domain
    mkdir -p src/Modules/Meetings/MyMeetings.Meetings.Application/MeetingGroupProposals
  '
```

Em `src/Modules/Meetings/MyMeetings.Meetings.Application/Contracts/`, crie `ProposeMeetingGroupCommand.cs` e `GetMemberMeetingGroupProposalsQuery.cs`.

```csharp
namespace MyMeetings.Meetings.Application.Contracts;

public sealed record ProposeMeetingGroupCommand(
    Guid MemberId, string Name, string? Description, string City, string CountryCode);
```

```csharp
namespace MyMeetings.Meetings.Application.Contracts;

public sealed record GetMemberMeetingGroupProposalsQuery(Guid MemberId);
```

O comando carrega os dados que o caso de uso precisa para agir. A consulta carrega apenas o filtro de autoria. O ID comum nos contratos é um `Guid`, que o handler transforma no `MemberId` do domínio quando precisa. Mantemos o `MeetingGroupProposalDto` do capítulo 4, com o ID, o nome e o código de situação.

Substitua `Contracts/IMeetingsModule.cs`, no mesmo projeto.

```csharp
namespace MyMeetings.Meetings.Application.Contracts;

public interface IMeetingsModule
{
    Task<Guid> ProposeMeetingGroupAsync(
        ProposeMeetingGroupCommand command, CancellationToken cancellationToken);

    Task<IReadOnlyList<MeetingGroupProposalDto>> GetProposalsAsync(
        GetMemberMeetingGroupProposalsQuery query, CancellationToken cancellationToken);
}
```

O resultado da escrita é o ID recém-criado. Ele funciona como recibo e permite reconhecer a mesma proposta na próxima consulta. A operação muda o estado mesmo devolvendo um resultado. O autor registra essa escolha de design porque devolver o ID é prático para quem chamou o comando. [ADR sobre retorno de comandos](https://github.com/kgrzybek/modular-monolith-with-ddd/blob/91c8ef24b4cb6ef558c95d8267fa07d68c7059f8/docs/architecture-decision-log/0008-allow-return-result-after-command-processing.md)

## 2. Implemente a escrita e a leitura

Os arquivos desta seção ficam em `src/Modules/Meetings/MyMeetings.Meetings.Application/MeetingGroupProposals/`. Os handlers expressam o que Application precisa da infraestrutura. A interface de escrita recebe um agregado. A interface de leitura retorna os DTOs da lista.

Crie `IMeetingGroupProposalRepository.cs`.

```csharp
using MyMeetings.Meetings.Domain.MeetingGroupProposals;

namespace MyMeetings.Meetings.Application.MeetingGroupProposals;

public interface IMeetingGroupProposalRepository
{
    Task AddAsync(MeetingGroupProposal proposal, CancellationToken cancellationToken);
}
```

Crie `IMeetingGroupProposalReader.cs`.

```csharp
using MyMeetings.Meetings.Application.Contracts;
using MyMeetings.Meetings.Domain.MeetingGroupProposals;

namespace MyMeetings.Meetings.Application.MeetingGroupProposals;

public interface IMeetingGroupProposalReader
{
    Task<IReadOnlyList<MeetingGroupProposalDto>> ListByMemberAsync(
        MemberId memberId, CancellationToken cancellationToken);
}
```

Crie `ProposeMeetingGroupHandler.cs`.

```csharp
using MyMeetings.Meetings.Application.Contracts;
using MyMeetings.Meetings.Domain.MeetingGroupProposals;

namespace MyMeetings.Meetings.Application.MeetingGroupProposals;

public sealed class ProposeMeetingGroupHandler(
    IMeetingGroupProposalRepository repository,
    TimeProvider clock)
{
    public async Task<Guid> HandleAsync(
        ProposeMeetingGroupCommand command, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var proposal = MeetingGroupProposal.ProposeNew(
            command.Name,
            command.Description,
            new MeetingGroupLocation(command.City, command.CountryCode),
            new MemberId(command.MemberId),
            clock.GetUtcNow());

        await repository.AddAsync(proposal, cancellationToken);
        return proposal.Id.Value;
    }
}
```

O handler coordena o caso de uso. Obtém a hora, pede ao agregado que crie a proposta e aguarda a inclusão antes de devolver o ID. O agregado decide como inicializar suas propriedades e seu estado. O repositório decide como guardar o objeto. Nas próximas etapas vamos ligar a fronteira da escrita a uma unidade de trabalho.

Crie `GetMemberMeetingGroupProposalsHandler.cs`.

```csharp
using MyMeetings.Meetings.Application.Contracts;
using MyMeetings.Meetings.Domain.MeetingGroupProposals;

namespace MyMeetings.Meetings.Application.MeetingGroupProposals;

public sealed class GetMemberMeetingGroupProposalsHandler(IMeetingGroupProposalReader reader)
{
    public Task<IReadOnlyList<MeetingGroupProposalDto>> HandleAsync(
        GetMemberMeetingGroupProposalsQuery query, CancellationToken cancellationToken)
    {
        return reader.ListByMemberAsync(new MemberId(query.MemberId), cancellationToken);
    }
}
```

A consulta pede os dados de um membro ao leitor. O retorno contém os campos da lista. Assim a interface recebe uma fotografia do que pode mostrar, e a operação de escrita continua dona das mudanças de estado.

## 3. Monte a implementação em memória

Em `src/Modules/Meetings/MyMeetings.Meetings.Infrastructure/`, crie `InMemoryMeetingGroupProposals.cs`.

```csharp
using System.Collections.Concurrent;
using MyMeetings.Meetings.Application.Contracts;
using MyMeetings.Meetings.Application.MeetingGroupProposals;
using MyMeetings.Meetings.Domain.MeetingGroupProposals;

namespace MyMeetings.Meetings.Infrastructure;

internal sealed class InMemoryMeetingGroupProposals :
    IMeetingGroupProposalRepository, IMeetingGroupProposalReader
{
    private readonly ConcurrentDictionary<MeetingGroupProposalId, MeetingGroupProposal> proposals = new();

    public Task AddAsync(MeetingGroupProposal proposal, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!proposals.TryAdd(proposal.Id, proposal))
        {
            throw new InvalidOperationException("Já existe uma proposta com este ID.");
        }

        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<MeetingGroupProposalDto>> ListByMemberAsync(
        MemberId memberId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        IReadOnlyList<MeetingGroupProposalDto> result = proposals.Values
            .Where(proposal => proposal.ProposedBy == memberId)
            .OrderBy(proposal => proposal.Name, StringComparer.Ordinal)
            .ThenBy(proposal => proposal.Id.Value)
            .Select(proposal => new MeetingGroupProposalDto(
                proposal.Id.Value, proposal.Name, proposal.Status.ToString()))
            .ToArray();

        return Task.FromResult(result);
    }
}
```

O dicionário aceita o acesso de requisições concorrentes. `TryAdd` grava uma entrada por ID sem sobrescrever outra. A consulta percorre uma fotografia da coleção, filtra o autor e cria DTOs. A ordem usa o nome e desempata pelo ID. Nesta etapa, as propostas desse armazenamento só são inseridas e lidas. Quando acrescentarmos operações que mudam seus estados, precisaremos proteger essas transições também durante a persistência. [Valores do ConcurrentDictionary](https://learn.microsoft.com/dotnet/api/system.collections.concurrent.concurrentdictionary-2.values?view=net-10.0)

Substitua `MeetingsModule.cs`, no mesmo projeto.

```csharp
using MyMeetings.Meetings.Application.Contracts;
using MyMeetings.Meetings.Application.MeetingGroupProposals;

namespace MyMeetings.Meetings.Infrastructure;

internal sealed class MeetingsModule(
    ProposeMeetingGroupHandler propose,
    GetMemberMeetingGroupProposalsHandler list) : IMeetingsModule
{
    public Task<Guid> ProposeMeetingGroupAsync(
        ProposeMeetingGroupCommand command, CancellationToken cancellationToken) =>
        propose.HandleAsync(command, cancellationToken);

    public Task<IReadOnlyList<MeetingGroupProposalDto>> GetProposalsAsync(
        GetMemberMeetingGroupProposalsQuery query, CancellationToken cancellationToken) =>
        list.HandleAsync(query, cancellationToken);
}
```

Substitua `MeetingsAutofacModule.cs`.

```csharp
using Autofac;
using MyMeetings.Meetings.Application.Contracts;
using MyMeetings.Meetings.Application.MeetingGroupProposals;

namespace MyMeetings.Meetings.Infrastructure;

public sealed class MeetingsAutofacModule : Module
{
    protected override void Load(ContainerBuilder builder)
    {
        builder.RegisterInstance(TimeProvider.System).As<TimeProvider>();

        builder.RegisterType<InMemoryMeetingGroupProposals>()
            .As<IMeetingGroupProposalRepository>()
            .As<IMeetingGroupProposalReader>()
            .SingleInstance();

        builder.RegisterType<ProposeMeetingGroupHandler>().InstancePerLifetimeScope();
        builder.RegisterType<GetMemberMeetingGroupProposalsHandler>().InstancePerLifetimeScope();

        builder.RegisterType<MeetingsModule>()
            .As<IMeetingsModule>()
            .InstancePerLifetimeScope();
    }
}
```

O registro serve as duas interfaces a partir de **uma única instância** do armazenamento. Com isso, um GET em outra requisição consegue ler o registro de um POST anterior. Os handlers e a fachada continuam com o escopo da requisição explicado no capítulo 4. Quando a API reiniciar, o dicionário em memória começará vazio.

## Siga um número por três leituras

Copie o `id` devolvido pela escrita. Chame-o de P. Na primeira consulta, procure a linha de P e confira também o nome. Na segunda, consulte sem escrever nada. Uma leitura que criasse uma proposta produziria uma linha a mais. Agora recrie só a API e procure P pela terceira vez.

É tentador atribuir a perda à separação entre o código que recebe o pedido e o que responde à consulta. Faça o experimento mental inverso. Se um único método gravasse e lesse a mesma lista em memória, o que sobraria depois que o processo terminasse? A mesma lista vazia.

Guarde o resultado. No capítulo 8 vamos enviar um novo pedido e repetir a terceira leitura com dados persistentes. O ID de hoje serve de comparação. Uma proposta que se perdeu na memória não surgirá no banco novo.

## 4. Traduza HTTP em comando e consulta

Crie `src/MyMeetings.Api/Modules/Meetings/ProposeMeetingGroupRequest.cs`.

```csharp
using System.ComponentModel.DataAnnotations;

namespace MyMeetings.Api.Modules.Meetings;

public sealed record ProposeMeetingGroupRequest(
    [Required] string Name,
    string? Description,
    [Required] string City,
    [Required, RegularExpression(@"\s*[A-Za-z]{2}\s*")] string CountryCode);
```

Substitua `src/MyMeetings.Api/Modules/Meetings/MeetingGroupProposalsController.cs`.

```csharp
using Microsoft.AspNetCore.Mvc;
using MyMeetings.Meetings.Application.Contracts;

namespace MyMeetings.Api.Modules.Meetings;

[ApiController]
[Route("api/meetings/meetingGroupProposals")]
public sealed class MeetingGroupProposalsController(IMeetingsModule meetings) : ControllerBase
{
    // A etapa de Identity vai fornecer este ID a partir da sessão.
    private static readonly Guid DemoMemberId = new("1fe309a4-343d-4809-b97e-0f0910209b83");

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<MeetingGroupProposalDto>>> Get(
        CancellationToken cancellationToken)
    {
        var query = new GetMemberMeetingGroupProposalsQuery(DemoMemberId);
        var proposals = await meetings.GetProposalsAsync(query, cancellationToken);
        return Ok(proposals);
    }

    [HttpPost]
    public async Task<IActionResult> Post(
        ProposeMeetingGroupRequest request, CancellationToken cancellationToken)
    {
        var command = new ProposeMeetingGroupCommand(
            DemoMemberId, request.Name, request.Description, request.City, request.CountryCode);

        var id = await meetings.ProposeMeetingGroupAsync(command, cancellationToken);
        return Ok(new { id });
    }
}
```

A API usa uma identidade fixa de demonstração. O JSON contém os dados do grupo, e o controller fornece o ID do membro às duas operações. Quando estudarmos Identity, vamos obter o ID da sessão e proteger as rotas. O atributo `[ApiController]` transforma a falha de validação do DTO HTTP em `400` antes da chamada ao comando. O domínio também valida seus valores para proteger outros caminhos que chamem o caso de uso. [Validação automática em controllers do ASP.NET Core](https://learn.microsoft.com/aspnet/core/web-api/?view=aspnetcore-10.0#automatic-http-400-responses)

No `Dockerfile` da raiz, acrescente esta linha imediatamente antes do `RUN dotnet restore src/MyMeetings.Api -p:NuGetAuditMode=all`. O projeto Domain agora está na cadeia de referências da API e precisa entrar na camada de restore.

```dockerfile
COPY src/Modules/Meetings/MyMeetings.Meetings.Domain/MyMeetings.Meetings.Domain.csproj src/Modules/Meetings/MyMeetings.Meetings.Domain/
```

## Exercícios

### Exercício 1 · Compare um recibo de escrita com a lista de leitura

Use Bash e Docker na raiz de `mymeetings-livro`. Para repetir o roteiro com uma coleção inicialmente vazia, o comando recria só o serviço da API depois do build. O PostgreSQL e o volume continuam disponíveis.

```bash
docker compose up -d --build
docker compose up -d --no-deps --force-recreate api
export BASE_URL="http://$(docker compose port api 8080)"
PRONTA="$(./m curl -fsS --retry 12 --retry-all-errors --retry-delay 1 \
  --max-time 5 "$BASE_URL/health/ready")"
(
  set -e
  trap 'echo "Confira o resultado e a etapa anterior." >&2' ERR
  test "$PRONTA" = Healthy
)

docker run --rm -i --network host -e BASE_URL python:3.13-slim python - <<'PY'
import json
import os
from urllib.error import HTTPError
from urllib.request import Request, urlopen
from uuid import UUID

url = os.environ["BASE_URL"] + "/api/meetings/meetingGroupProposals"

def list_proposals():
    with urlopen(url, timeout=10) as response:
        assert response.status == 200
        return json.load(response)

def propose(data):
    request = Request(
        url,
        data=json.dumps(data).encode(),
        headers={"Content-Type": "application/json"},
        method="POST",
    )
    with urlopen(request, timeout=10) as response:
        assert response.status == 200
        return json.load(response)

def verify_invalid(data):
    try:
        propose(data)
    except HTTPError as error:
        with error:
            assert error.code == 400
    else:
        raise AssertionError("O servidor aceitou uma proposta inválida.")

assert list_proposals() == []

proposal = {
    "name": "Arquitetura no Recife",
    "city": "Recife",
    "countryCode": "br",
}
receipt = propose(proposal)
assert set(receipt) == {"id"}
first_id = UUID(receipt["id"])

initial = list_proposals()
assert initial == [{
    "id": str(first_id),
    "name": proposal["name"],
    "statusCode": "InVerification",
}]
assert list_proposals() == initial

verify_invalid({**proposal, "name": " "})
verify_invalid({**proposal, "countryCode": "BR1"})
assert list_proposals() == initial

second_id = UUID(propose(proposal)["id"])
assert first_id != second_id
after = list_proposals()
assert len(after) == 2
assert {item["id"] for item in after} == {str(first_id), str(second_id)}
assert all(item["statusCode"] == "InVerification" for item in after)
print("Recibo, consulta repetida, validação HTTP 400 e identidades distintas verificados.")
PY
```

O recibo do POST traz um ID. O GET mostra onde encontrá-lo e o estado `InVerification`. Duas consultas seguidas devolvem a mesma lista. Uma entrada inválida recebe `400` e o conteúdo permanece igual. Nesta etapa, enviar dois comandos válidos com o mesmo nome registra duas propostas diferentes. O nome serve para a pessoa reconhecer o grupo, e o ID permite distinguir as propostas.

### Exercício 2 · Descubra o que a memória preserva

Continue no mesmo terminal. Ao reiniciar, uma porta escolhida pelo Docker pode mudar. Consulte o endereço publicado outra vez. Assim você distingue uma lista vazia de uma pergunta enviada à porta antiga.

```bash
docker compose restart api
export BASE_URL="http://$(docker compose port api 8080)"

PRONTA="$(./m curl -fsS --retry 12 --retry-all-errors --retry-delay 1 \
  --max-time 5 "$BASE_URL/health/ready")"
(
  set -e
  trap 'echo "Confira o resultado e a etapa anterior." >&2' ERR
  test "$PRONTA" = Healthy
)

LISTA="$(./m curl -fsS "$BASE_URL/api/meetings/meetingGroupProposals")"
(
  set -e
  trap 'echo "Confira o resultado e a etapa anterior." >&2' ERR
  test "$LISTA" = '[]'
  printf '%s\n' "$LISTA"
)
```

O PostgreSQL continua disponível e a API volta a informar `Healthy`. A lista fica vazia porque as propostas estavam no processo anterior. Se substituirmos o armazenamento por uma implementação persistente, o teste esperado para esse ponto muda. As mesmas propostas precisarão aparecer depois do reinício com os IDs originais.

### Exercício 3 · Repita as regras do agregado em Release

```bash
docker run --rm \
  --mount "type=bind,source=$PWD,target=/referencia,readonly" \
  mcr.microsoft.com/dotnet/sdk:10.0.405 sh -ec '
    mkdir /tmp/mymeetings
    cp -R /referencia/global.json /referencia/src /referencia/tests /tmp/mymeetings/
    cd /tmp/mymeetings
    dotnet test tests/MyMeetings.Meetings.Domain.Tests \
      --configuration Release -p:NuGetAuditMode=all
  '
```

Espere os dez casos do capítulo 5 passando, incluindo a recusa da segunda aprovação. Ao terminar, use `docker compose down`. No [próximo capítulo](07%20-%20Atravesse%20o%20pipeline%20do%20comando.md) vamos acompanhar o comando por um pipeline que organiza a validação e a unidade de trabalho em torno do handler.
