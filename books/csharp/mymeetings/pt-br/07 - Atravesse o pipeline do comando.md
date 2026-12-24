# 7. Atravesse o pipeline do comando

Lia deixou o nome em branco. Segundos depois corrigiu o formulário e tentou outra vez. Ela só quer criar um grupo. Como registrar as duas tentativas sem guardar dois pedidos?

## Mapa do capítulo

- Despachar o comando de criar proposta pelo MediatR e conservar o caminho de leitura.
- Montar os decorators de logs, validação e Unit of Work com Autofac.
- Tornar uma proposta visível só após confirmar a escrita.
- Verificar em Release no Docker o sucesso, a recusa da entrada inválida e o descarte de uma escrita pendente quando o handler falha.

## Em que momento o POST pode devolver o ID?

No [capítulo 6](06%20-%20Separe%20escrita%20e%20leitura%20com%20CQRS.md), a fachada chamava diretamente o handler. Quando Lia enviava uma proposta, o repositório a colocava no dicionário e o handler devolvia o ID. Vamos manter a resposta HTTP e dar ao comando um percurso explícito. Antes de chegar ao handler, ele será registrado nos logs e validado. Ao voltar, suas alterações serão confirmadas antes de chegar à API.

![Diagrama original. O decorator de logs envolve o de validação, que envolve o de Unit of Work. No centro fica o handler.](imagens/decorators.jpg)

*Figura 1. Decorators em torno do handler. Kamil Grzybek, licença MIT.*

O autor aplica o padrão **Decorator** aos comandos para compartilhar responsabilidades que se repetem. Cada decorator oferece a mesma interface do handler e recebe o próximo objeto da cadeia. Pode agir antes, depois ou decidir encerrar o percurso. Nesta edição, o MediatR localiza o handler pelo tipo do comando, e o Autofac monta os decorators em volta dele. Os dois trabalham dentro do processo da API. O barramento de eventos entre os módulos entra quando estudarmos outbox e inbox. [Responsabilidades transversais no MyMeetings original](https://github.com/kgrzybek/modular-monolith-with-ddd/blob/91c8ef24b4cb6ef558c95d8267fa07d68c7059f8/README.md#36-cross-cutting-concerns) · [Decorators no Autofac](https://autofac.readthedocs.io/en/latest/advanced/adapters-decorators.html)

## Duas entradas e dois caminhos de volta

Imagine um caderno ao lado de quem recebe os pedidos. Na primeira linha alguém anota a chegada. Quem confere os dados encontra o campo vazio e devolve a ficha. A primeira linha termina com uma recusa. Na segunda tentativa a ficha segue, é preparada, passa a ficar disponível para consulta e só então recebe a anotação de sucesso.

Vamos envolver uma operação com outra. A camada externa registra a chegada, chama a próxima e espera para anotar o resultado. Chamamos essa forma de organizar o código de **decorator**. Na ida, siga o registro, a validação, o preparo da unidade de trabalho e a execução do pedido. Na volta, procure quem confirma a gravação antes de o registro anunciar sucesso.

Mova mentalmente o registro para depois da validação. O envio válido continua visível. O nome vazio interrompe a chamada antes da primeira anotação. A ausência da recusa no caderno passou a ter duas explicações. A pessoa pode não ter tentado ou o caderno pode estar no lugar errado.

![A chegada é registrada antes da validação. Dados válidos seguem para gravação, os inválidos são recusados. O resultado volta a quem registrou a chegada.](imagens/percurso-07.png)

*Encontros · Tucanuvem. Duas entradas e dois caminhos de volta*

## 1. Faça o comando passar pelo MediatR

Na raiz de `mymeetings-livro`, rode em Bash. Fixamos o MediatR em `12.5.0`, um patch da série 12 usada no projeto de referência. O FluentValidation será usado pelo decorator de entrada. O pacote de logging fornece os contratos e métodos usados pelo decorator de logs. [MediatR 12.5.0](https://www.nuget.org/packages/MediatR/12.5.0) · [FluentValidation 12.2.0](https://www.nuget.org/packages/FluentValidation/12.2.0) · [Logging no .NET](https://learn.microsoft.com/dotnet/core/extensions/logging)

```bash
docker run --rm \
  --user "$(id -u):$(id -g)" \
  --env DOTNET_CLI_HOME=/tmp/mymeetings-dotnet \
  --mount "type=bind,source=$PWD,target=/workspace" \
  --workdir /workspace \
  mcr.microsoft.com/dotnet/sdk:10.0.405 sh -ec '
    application=src/Modules/Meetings/MyMeetings.Meetings.Application
    infrastructure=src/Modules/Meetings/MyMeetings.Meetings.Infrastructure

    dotnet add "$application" package MediatR --version 12.5.0 --no-restore
    dotnet add "$infrastructure" package FluentValidation --version 12.2.0 --no-restore
    dotnet add "$infrastructure" package Microsoft.Extensions.Logging.Abstractions \
      --version 10.0.16 --no-restore

    mkdir -p "$infrastructure/Processing" tests/MyMeetings.Meetings.Infrastructure.Tests
  '
```

Substitua `src/Modules/Meetings/MyMeetings.Meetings.Application/Contracts/ProposeMeetingGroupCommand.cs`.

```csharp
using MediatR;

namespace MyMeetings.Meetings.Application.Contracts;

public sealed record ProposeMeetingGroupCommand(
    Guid MemberId, string Name, string? Description, string City, string CountryCode)
    : IRequest<Guid>;
```

Substitua `src/Modules/Meetings/MyMeetings.Meetings.Application/MeetingGroupProposals/ProposeMeetingGroupHandler.cs`. O comportamento do capítulo 6 segue dentro de `Handle`, a operação do contrato que o MediatR resolve.

```csharp
using MediatR;
using MyMeetings.Meetings.Application.Contracts;
using MyMeetings.Meetings.Domain.MeetingGroupProposals;

namespace MyMeetings.Meetings.Application.MeetingGroupProposals;

public sealed class ProposeMeetingGroupHandler(
    IMeetingGroupProposalRepository repository,
    TimeProvider clock) : IRequestHandler<ProposeMeetingGroupCommand, Guid>
{
    public async Task<Guid> Handle(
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

Os arquivos de Infrastructure nas próximas seções ficam em `src/Modules/Meetings/MyMeetings.Meetings.Infrastructure/`. Lá, substitua `MeetingsModule.cs`. A fachada envia o comando com `ISender` e continua chamando diretamente o handler de leitura.

```csharp
using MediatR;
using MyMeetings.Meetings.Application.Contracts;
using MyMeetings.Meetings.Application.MeetingGroupProposals;

namespace MyMeetings.Meetings.Infrastructure;

internal sealed class MeetingsModule(
    ISender sender,
    GetMemberMeetingGroupProposalsHandler list) : IMeetingsModule
{
    public Task<Guid> ProposeMeetingGroupAsync(
        ProposeMeetingGroupCommand command, CancellationToken cancellationToken) =>
        sender.Send(command, cancellationToken);

    public Task<IReadOnlyList<MeetingGroupProposalDto>> GetProposalsAsync(
        GetMemberMeetingGroupProposalsQuery query, CancellationToken cancellationToken) =>
        list.HandleAsync(query, cancellationToken);
}
```

### Pare na primeira chamada

Siga só a proposta válida. A fachada entrega um comando ao mediador. A pergunta agora é quem o recebe. Localize o `Handle` que aceita esse tipo e a linha que devolve o identificador. Se a execução parasse naquela linha, outra pessoa já conseguiria ler o pedido? Reserve uma coluna para “preparado” e outra para “visível”. Vamos precisar das duas no teste de descarte.

## 2. Separe preparar de confirmar

Quando o handler chama `AddAsync`, a proposta será guardada na lista de alterações pendentes do comando. O commit é o ponto em que essas alterações ficam visíveis para a consulta. A separação permite trocar o mecanismo de confirmação sem exigir que cada handler passe a administrar sua própria transação. [Unit of Work](https://martinfowler.com/eaaCatalog/unitOfWork.html)

Substitua `InMemoryMeetingGroupProposals.cs`. Esta classe é o armazenamento confirmado, compartilhado pelas requisições.

```csharp
using MyMeetings.Meetings.Application.Contracts;
using MyMeetings.Meetings.Application.MeetingGroupProposals;
using MyMeetings.Meetings.Domain.MeetingGroupProposals;

namespace MyMeetings.Meetings.Infrastructure;

internal sealed class InMemoryMeetingGroupProposals : IMeetingGroupProposalReader
{
    private readonly object gate = new();
    private readonly Dictionary<MeetingGroupProposalId, MeetingGroupProposal> proposals = new();

    internal void Commit(IReadOnlyDictionary<MeetingGroupProposalId, MeetingGroupProposal> pending)
    {
        lock (gate)
        {
            if (pending.Keys.Any(proposals.ContainsKey))
            {
                throw new InvalidOperationException("Já existe uma proposta com um ID deste lote.");
            }

            foreach (var (id, proposal) in pending)
            {
                proposals.Add(id, proposal);
            }
        }
    }

    public Task<IReadOnlyList<MeetingGroupProposalDto>> ListByMemberAsync(
        MemberId memberId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        MeetingGroupProposal[] snapshot;
        lock (gate)
        {
            snapshot = proposals.Values.ToArray();
        }

        IReadOnlyList<MeetingGroupProposalDto> result = snapshot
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

O mesmo `lock` protege a confirmação e a captura da lista. Conferimos todos os IDs antes de adicionar a primeira entrada. Assim, se um ID já estiver confirmado, todo o lote falha e a consulta continua vendo só o que já estava gravado. O lock também impede que a consulta copie o dicionário no meio da inserção. Essa sincronização vale para o processo único deste capítulo.

Crie `Processing/IUnitOfWork.cs`.

```csharp
namespace MyMeetings.Meetings.Infrastructure.Processing;

internal interface IUnitOfWork
{
    Task CommitAsync(CancellationToken cancellationToken);
    void Rollback();
}
```

Crie `Processing/InMemoryProposalUnitOfWork.cs`.

```csharp
using MyMeetings.Meetings.Application.MeetingGroupProposals;
using MyMeetings.Meetings.Domain.MeetingGroupProposals;

namespace MyMeetings.Meetings.Infrastructure.Processing;

internal sealed class InMemoryProposalUnitOfWork(InMemoryMeetingGroupProposals store) :
    IMeetingGroupProposalRepository, IUnitOfWork
{
    private readonly Dictionary<MeetingGroupProposalId, MeetingGroupProposal> pending = new();

    public Task AddAsync(MeetingGroupProposal proposal, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!pending.TryAdd(proposal.Id, proposal))
        {
            throw new InvalidOperationException("A proposta já está pendente neste lote.");
        }

        return Task.CompletedTask;
    }

    public Task CommitAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        store.Commit(pending);
        pending.Clear();
        return Task.CompletedTask;
    }

    public void Rollback() => pending.Clear();
}
```

O repositório de escrita e a Unit of Work serão duas interfaces da mesma instância por requisição. Assim o handler prepara as alterações no mesmo lote que o decorator vai confirmar. Neste laboratório cada POST executa um único comando. O rollback descarta o lote em memória. Quando a escrita for para PostgreSQL, a unidade de trabalho vai usar a transação do banco para confirmar juntas as alterações do comando.

## 3. Valide, coordene o commit e registre o resultado

Crie `Processing/ProposeMeetingGroupValidator.cs`.

```csharp
using FluentValidation;
using MyMeetings.Meetings.Application.Contracts;

namespace MyMeetings.Meetings.Infrastructure.Processing;

internal sealed class ProposeMeetingGroupValidator : AbstractValidator<ProposeMeetingGroupCommand>
{
    public ProposeMeetingGroupValidator()
    {
        RuleFor(command => command.MemberId)
            .NotEmpty().WithMessage("Informe o membro da proposta.");

        RuleFor(command => command.Name)
            .NotEmpty().WithMessage("Informe o nome da proposta.");

        RuleFor(command => command.City)
            .NotEmpty().WithMessage("Informe a cidade do grupo.");

        RuleFor(command => command.CountryCode)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Informe o código do país.")
            .Matches(@"\A\s*[A-Za-z]{2}\s*\z").WithMessage("Use duas letras ASCII no código do país.");
    }
}
```

A validação do comando permite devolver todos os problemas de entrada de uma vez. A fábrica e os *value objects* continuam protegendo seus valores. São verificações em pontos diferentes. O decorator vai validar antes de chamar o handler, e as regras no domínio também se aplicam quando alguém usa o agregado em outro caso de uso.

Crie `Processing/ProposalValidationDecorator.cs`.

```csharp
using FluentValidation;
using MediatR;
using MyMeetings.Meetings.Application.Contracts;

namespace MyMeetings.Meetings.Infrastructure.Processing;

internal sealed class ProposalValidationDecorator(
    IRequestHandler<ProposeMeetingGroupCommand, Guid> next,
    IValidator<ProposeMeetingGroupCommand> validator)
    : IRequestHandler<ProposeMeetingGroupCommand, Guid>
{
    public async Task<Guid> Handle(
        ProposeMeetingGroupCommand command, CancellationToken cancellationToken)
    {
        await validator.ValidateAndThrowAsync(command, cancellationToken);
        return await next.Handle(command, cancellationToken);
    }
}
```

Se a entrada for inválida, a exceção interrompe a cadeia antes de chegar à unidade de trabalho. Usamos a chamada assíncrona do FluentValidation e encaminhamos o token de cancelamento. [Validação assíncrona no FluentValidation](https://docs.fluentvalidation.net/en/latest/async.html)

Crie `Processing/ProposalUnitOfWorkDecorator.cs`.

```csharp
using MediatR;
using MyMeetings.Meetings.Application.Contracts;

namespace MyMeetings.Meetings.Infrastructure.Processing;

internal sealed class ProposalUnitOfWorkDecorator(
    IRequestHandler<ProposeMeetingGroupCommand, Guid> next,
    IUnitOfWork unitOfWork)
    : IRequestHandler<ProposeMeetingGroupCommand, Guid>
{
    public async Task<Guid> Handle(
        ProposeMeetingGroupCommand command, CancellationToken cancellationToken)
    {
        try
        {
            var id = await next.Handle(command, cancellationToken);
            await unitOfWork.CommitAsync(cancellationToken);
            return id;
        }
        catch
        {
            unitOfWork.Rollback();
            throw;
        }
    }
}
```

O handler conhece o ID antes do commit. O decorator só entrega esse ID depois da confirmação. Se o handler falhar ou o commit encontrar um conflito, o lote é descartado e o erro original sobe na cadeia.

Crie `Processing/ProposalLoggingDecorator.cs`.

```csharp
using FluentValidation;
using MediatR;
using Microsoft.Extensions.Logging;
using MyMeetings.Meetings.Application.Contracts;

namespace MyMeetings.Meetings.Infrastructure.Processing;

internal sealed class ProposalLoggingDecorator(
    IRequestHandler<ProposeMeetingGroupCommand, Guid> next,
    ILogger<ProposalLoggingDecorator> logger)
    : IRequestHandler<ProposeMeetingGroupCommand, Guid>
{
    public async Task<Guid> Handle(
        ProposeMeetingGroupCommand command, CancellationToken cancellationToken)
    {
        const string operation = nameof(ProposeMeetingGroupCommand);
        logger.LogInformation("Comando recebido {Command}", operation);

        try
        {
            var id = await next.Handle(command, cancellationToken);
            logger.LogInformation("Comando confirmado {Command} {ProposalId}", operation, id);
            return id;
        }
        catch (ValidationException)
        {
            logger.LogInformation("Comando recusado {Command}", operation);
            throw;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            logger.LogInformation("Comando cancelado {Command}", operation);
            throw;
        }
        catch (Exception error)
        {
            logger.LogError("Comando falhou {Command} {ErrorType}", operation, error.GetType().Name);
            throw;
        }
    }
}
```

Os parâmetros do log registram o nome do comando e, no sucesso, o ID confirmado. Os dados do formulário ficam de fora. Como o logger envolve toda a cadeia, ele observa a recusa antes da escrita e só registra uma confirmação quando o commit já terminou.

## 4. Ligue a cadeia ao host

Substitua `MeetingsAutofacModule.cs` em Infrastructure.

```csharp
using Autofac;
using FluentValidation;
using MediatR;
using MyMeetings.Meetings.Application.Contracts;
using MyMeetings.Meetings.Application.MeetingGroupProposals;
using MyMeetings.Meetings.Infrastructure.Processing;

namespace MyMeetings.Meetings.Infrastructure;

public sealed class MeetingsAutofacModule : Module
{
    protected override void Load(ContainerBuilder builder)
    {
        builder.RegisterInstance(TimeProvider.System).As<TimeProvider>();

        builder.RegisterType<InMemoryMeetingGroupProposals>()
            .AsSelf()
            .As<IMeetingGroupProposalReader>()
            .SingleInstance();

        builder.RegisterType<InMemoryProposalUnitOfWork>()
            .As<IMeetingGroupProposalRepository>()
            .As<IUnitOfWork>()
            .InstancePerLifetimeScope();

        builder.RegisterType<ProposeMeetingGroupValidator>()
            .As<IValidator<ProposeMeetingGroupCommand>>()
            .InstancePerLifetimeScope();

        builder.RegisterDecorator<ProposalUnitOfWorkDecorator, IRequestHandler<ProposeMeetingGroupCommand, Guid>>();
        builder.RegisterDecorator<ProposalValidationDecorator, IRequestHandler<ProposeMeetingGroupCommand, Guid>>();
        builder.RegisterDecorator<ProposalLoggingDecorator, IRequestHandler<ProposeMeetingGroupCommand, Guid>>();

        builder.RegisterType<GetMemberMeetingGroupProposalsHandler>().InstancePerLifetimeScope();
        builder.RegisterType<MeetingsModule>().As<IMeetingsModule>().InstancePerLifetimeScope();
    }
}
```

O Autofac aplica os decorators na ordem em que são registrados. O último envolve os anteriores. Por isso, da perspectiva de quem chama, o primeiro a entrar é o de logs, depois a validação, depois a Unit of Work, e então o handler. Na volta, a unidade de trabalho confirma as alterações antes de o log escrever a confirmação. O registro é específico para o comando de proposta, então a consulta continua usando seu caminho próprio.

Atualize `src/MyMeetings.Api/Program.cs` com os imports e o registro abaixo. Coloque os imports junto aos existentes e o registro antes de `var app = builder.Build();`. Mantenha o registro de `MeetingsAutofacModule` e os health checks do capítulo 4. O MediatR encontra o handler na assembly de Application, e o Autofac aplica os decorators ao serviço `IRequestHandler` registrado.

```csharp
using MediatR;
using MyMeetings.Meetings.Application.MeetingGroupProposals;
```

```csharp
builder.Services.AddMediatR(options =>
    options.RegisterServicesFromAssemblyContaining<ProposeMeetingGroupHandler>());
```

### Faça a volta de fora para dentro

Leia os três `RegisterDecorator` de baixo para cima. O último envolve os anteriores. Cubra o registro do validador com a mão e pergunte onde uma entrada inválida seria recusada. Destape a linha e procure o ponto em que a chamada deixa de avançar. A resposta explica por que podemos saber da recusa sem abrir um lote de escrita.

## 5. Traduza a recusa do comando para HTTP

Substitua `src/MyMeetings.Api/Modules/Meetings/ProposeMeetingGroupRequest.cs`. Os campos são anuláveis na entrada HTTP. Se estiverem ausentes, o controller passa um valor vazio ao comando e o validator devolve o erro com o nome do campo. O ASP.NET Core continua tratando JSON malformado e erros de conversão antes de ativar a action.

```csharp
namespace MyMeetings.Api.Modules.Meetings;

public sealed record ProposeMeetingGroupRequest(
    string? Name, string? Description, string? City, string? CountryCode);
```

Substitua `src/MyMeetings.Api/Modules/Meetings/MeetingGroupProposalsController.cs`.

```csharp
using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using MyMeetings.Meetings.Application.Contracts;

namespace MyMeetings.Api.Modules.Meetings;

[ApiController]
[Route("api/meetings/meetingGroupProposals")]
public sealed class MeetingGroupProposalsController(IMeetingsModule meetings) : ControllerBase
{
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
            DemoMemberId,
            request.Name ?? string.Empty,
            request.Description,
            request.City ?? string.Empty,
            request.CountryCode ?? string.Empty);

        try
        {
            var id = await meetings.ProposeMeetingGroupAsync(command, cancellationToken);
            return Ok(new { id });
        }
        catch (ValidationException error)
        {
            foreach (var failure in error.Errors)
            {
                ModelState.AddModelError(failure.PropertyName, failure.ErrorMessage);
            }

            return ValidationProblem(ModelState);
        }
    }
}
```

A tradução para `400` acontece na borda HTTP. Os handlers continuam lidando com comandos e regras. O exercício a seguir envia um JSON válido com campos inválidos. Assim a requisição alcança o pipeline e permite observar a recusa no log.

## Exercícios

### Exercício 1 · Siga um sucesso e uma recusa pela API

Na raiz da solução, use Bash e Docker. O roteiro recria a API para começar com o armazenamento vazio. O cliente em Python recebe apenas o endereço publicado e imprime o ID confirmado. O Bash guarda esse ID e encaminha o log do Compose a um segundo cliente sem rede. Assim nenhum desses processos precisa controlar o Docker. Ele envia duas requisições de escrita e consulta o resultado de cada uma.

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

ID=$(docker run --rm -i --network host -e BASE_URL python:3.13-slim python - <<'PY'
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

def submit(data):
    return urlopen(Request(
        url,
        data=json.dumps(data).encode(),
        headers={"Content-Type": "application/json"},
        method="POST",
    ), timeout=10)

assert list_proposals() == []
proposal = {
    "name": "Arquitetura no Recife",
    "description": "texto-do-formulario-fora-dos-logs",
    "city": "Recife",
    "countryCode": "BR",
}

with submit(proposal) as response:
    assert response.status == 200
    proposal_id = str(UUID(json.load(response)["id"]))

expected = [{"id": proposal_id, "name": proposal["name"], "statusCode": "InVerification"}]
assert list_proposals() == expected

try:
    with submit({**proposal, "name": " ", "countryCode": "BR1"}):
        raise AssertionError("O comando inválido passou pela validação.")
except HTTPError as error:
    with error:
        assert error.code == 400
        assert set(json.load(error)["errors"]) == {"Name", "CountryCode"}

assert list_proposals() == expected

print(proposal_id)
PY
) || exit 1
docker compose logs --no-color api | docker run --rm -i --network none python:3.13-slim python -c '
import sys
proposal_id = sys.argv[1]
logs = sys.stdin.read()
received = "Comando recebido ProposeMeetingGroupCommand"
confirmed = f"Comando confirmado ProposeMeetingGroupCommand {proposal_id}"
refused = "Comando recusado ProposeMeetingGroupCommand"
assert logs.count(received) == 2
assert logs.count("Comando confirmado ProposeMeetingGroupCommand") == 1
assert logs.index(received) < logs.index(confirmed) < logs.rindex(received) < logs.index(refused)
assert "Arquitetura no Recife" not in logs and "texto-do-formulario-fora-dos-logs" not in logs
print("Sucesso confirmado, recusa HTTP 400, leitura estável e sequência dos logs verificados.")
' "$ID"
```

O log contém duas entradas de comando recebido, uma confirmação e uma recusa. A consulta mostra só a proposta confirmada. Pense no que aconteceria com a recusa se o decorator de logs ficasse dentro do de validação. A exceção poderia interromper o percurso antes de alcançar o logger.

### Exercício 2 · Confirme e descarte lotes em testes de infraestrutura

No `.csproj` de Meetings.Infrastructure, acrescente este grupo dentro de `<Project>`. A opção dá ao assembly de testes acesso aos tipos internos para testar o mecanismo sem ampliar a API pública do módulo.

```xml
<ItemGroup>
  <InternalsVisibleTo Include="MyMeetings.Meetings.Infrastructure.Tests" />
</ItemGroup>
```

Crie `tests/MyMeetings.Meetings.Infrastructure.Tests/MyMeetings.Meetings.Infrastructure.Tests.csproj`.

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
    <IsTestProject>true</IsTestProject>
    <IsPackable>false</IsPackable>
  </PropertyGroup>

  <ItemGroup>
    <PackageReference Include="Microsoft.NET.Test.Sdk" Version="18.13.0" />
    <PackageReference Include="NUnit" Version="4.5.1" />
    <PackageReference Include="NUnit3TestAdapter" Version="6.4.0" PrivateAssets="all" />
  </ItemGroup>

  <ItemGroup>
    <ProjectReference Include="../../src/Modules/Meetings/MyMeetings.Meetings.Infrastructure/MyMeetings.Meetings.Infrastructure.csproj" />
  </ItemGroup>
</Project>
```

Crie `tests/MyMeetings.Meetings.Infrastructure.Tests/ProposalUnitOfWorkTests.cs`.

```csharp
using MediatR;
using MyMeetings.Meetings.Application.Contracts;
using MyMeetings.Meetings.Domain.MeetingGroupProposals;
using MyMeetings.Meetings.Infrastructure;
using MyMeetings.Meetings.Infrastructure.Processing;
using NUnit.Framework;

namespace MyMeetings.Meetings.Infrastructure.Tests;

public sealed class ProposalUnitOfWorkTests
{
    private static readonly MemberId Author = new(Guid.Parse("11d61a17-6de7-4f8f-aa56-c7a85366e086"));

    [Test]
    public async Task Lote_pendente_fica_visivel_depois_do_commit()
    {
        var store = new InMemoryMeetingGroupProposals();
        var unit = new InMemoryProposalUnitOfWork(store);
        var proposal = NewProposal();

        await unit.AddAsync(proposal, CancellationToken.None);
        Assert.That(await store.ListByMemberAsync(Author, CancellationToken.None), Is.Empty);

        await unit.CommitAsync(CancellationToken.None);
        var rows = await store.ListByMemberAsync(Author, CancellationToken.None);
        Assert.That(rows.Select(row => row.Id), Is.EqualTo(new[] { proposal.Id.Value }));
    }

    [Test]
    public async Task Decorator_descarta_a_escrita_quando_o_handler_falha()
    {
        var store = new InMemoryMeetingGroupProposals();
        var unit = new InMemoryProposalUnitOfWork(store);
        var failingHandler = new StagesThenFailsHandler(unit);
        var decorator = new ProposalUnitOfWorkDecorator(failingHandler, unit);
        var command = new ProposeMeetingGroupCommand(Author.Value, "Arquitetura", null, "Recife", "BR");

        var error = Assert.ThrowsAsync<InvalidOperationException>(
            async () => await decorator.Handle(command, CancellationToken.None));

        Assert.That(error!.Message, Is.EqualTo("Falha de teste depois de preparar a proposta."));
        Assert.That(await store.ListByMemberAsync(Author, CancellationToken.None), Is.Empty);
        await unit.CommitAsync(CancellationToken.None);
        Assert.That(await store.ListByMemberAsync(Author, CancellationToken.None), Is.Empty);
    }

    [Test]
    public async Task Conflito_de_identidade_recusa_o_lote_inteiro()
    {
        var store = new InMemoryMeetingGroupProposals();
        var existing = NewProposal();
        var firstUnit = new InMemoryProposalUnitOfWork(store);
        await firstUnit.AddAsync(existing, CancellationToken.None);
        await firstUnit.CommitAsync(CancellationToken.None);

        var secondUnit = new InMemoryProposalUnitOfWork(store);
        await secondUnit.AddAsync(NewProposal(), CancellationToken.None);
        await secondUnit.AddAsync(existing, CancellationToken.None);

        Assert.ThrowsAsync<InvalidOperationException>(
            async () => await secondUnit.CommitAsync(CancellationToken.None));

        var rows = await store.ListByMemberAsync(Author, CancellationToken.None);
        Assert.That(rows.Select(row => row.Id), Is.EqualTo(new[] { existing.Id.Value }));
    }

    private static MeetingGroupProposal NewProposal() =>
        MeetingGroupProposal.ProposeNew(
            "Arquitetura", null, new MeetingGroupLocation("Recife", "BR"), Author,
            new DateTimeOffset(2026, 12, 15, 21, 0, 0, TimeSpan.Zero));

    private sealed class StagesThenFailsHandler(InMemoryProposalUnitOfWork unit)
        : IRequestHandler<ProposeMeetingGroupCommand, Guid>
    {
        public async Task<Guid> Handle(
            ProposeMeetingGroupCommand command, CancellationToken cancellationToken)
        {
            await unit.AddAsync(NewProposal(), cancellationToken);
            throw new InvalidOperationException("Falha de teste depois de preparar a proposta.");
        }
    }
}
```

O segundo caso usa um handler de teste que prepara a escrita e falha antes de retornar. O commit explícito depois da falha serve para inspecionar o descarte. Se o decorator tivesse deixado a proposta no lote, esse commit a tornaria visível. O terceiro caso prepara uma proposta nova antes de incluir o ID conflitante, para detectar uma implementação que grave parte do lote e só então descubra o conflito.

Na raiz da solução, adicione o projeto de testes e rode as duas suítes em um container do SDK.

```bash
docker run --rm \
  --user "$(id -u):$(id -g)" \
  --env DOTNET_CLI_HOME=/tmp/mymeetings-dotnet \
  --mount "type=bind,source=$PWD,target=/workspace" \
  --workdir /workspace \
  mcr.microsoft.com/dotnet/sdk:10.0.405 dotnet sln MyMeetings.slnx add \
    tests/MyMeetings.Meetings.Infrastructure.Tests

docker run --rm \
  --mount "type=bind,source=$PWD,target=/referencia,readonly" \
  mcr.microsoft.com/dotnet/sdk:10.0.405 sh -ec '
    mkdir /tmp/mymeetings
    cp -R /referencia/global.json /referencia/src /referencia/tests /tmp/mymeetings/
    cd /tmp/mymeetings
    dotnet test tests/MyMeetings.Meetings.Domain.Tests \
      --configuration Release -p:NuGetAuditMode=all
    dotnet test tests/MyMeetings.Meetings.Infrastructure.Tests \
      --configuration Release -p:NuGetAuditMode=all
  '
```

Espere dez casos de domínio e três de infraestrutura passando. Ao terminar, use `docker compose down`. No [próximo capítulo](08%20-%20Leve%20a%20proposta%20de%20Meetings%20at%C3%A9%20Administration.md) vamos ligar essa fronteira de confirmação à persistência no PostgreSQL e aproveitar o commit para gravar a proposta e sua mensagem de outbox juntas.
