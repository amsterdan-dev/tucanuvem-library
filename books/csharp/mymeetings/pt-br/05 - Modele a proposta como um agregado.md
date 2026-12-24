# 5. Modele a proposta como um agregado

Lia propõe um grupo de leitura e outro de palestras. Os dois se reúnem no Recife. A moderação aprova o primeiro. O segundo ficou aprovado também?

## Mapa do capítulo

- Identificar a proposta e distinguir seu ID do ID do membro que a enviou.
- Modelar a localização com um *value object* imutável e testar sua igualdade.
- Proteger a transição de `InVerification` para `Accepted` no próprio agregado.
- Executar os testes em Release no Docker e verificar que eles detectam a perda da regra.

## A regra que Meetings precisa proteger

No [capítulo 4](04%20-%20Abra%20a%20primeira%20entrada%20HTTP%20de%20Meetings.md), a API aprendeu a pedir uma lista de propostas por meio da fachada de Meetings. Agora, vamos dar comportamento à proposta que aparecerá nessa lista. Volte à faixa superior do quadro do capítulo 2 e encontre o ponto em que Meetings recebe a aprovação e a aplica à proposta. A decisão original pertence a Administration. Meetings mantém sua própria proposta e precisa impedir que ela passe pela mesma transição duas vezes.

![Quadro da proposta de grupo. A decisão de Administration volta para a proposta no módulo Meetings.](imagens/proposta-de-grupo.jpg)

*Figura 1. Quadro de Event Storming da proposta de grupo. Kamil Grzybek, licença MIT.*

Um **agregado** é a unidade do modelo que mantém certas regras verdadeiras a cada mudança. Sua raiz é a entrada para alterar esse estado. No nosso caso, a raiz é `MeetingGroupProposal`. Ela contém a identidade, o autor, a localização e o estado. A regra que vamos proteger é uma **invariante**. Uma proposta em avaliação pode receber a aprovação uma vez. O código que tenta atualizar a proposta chama um método que verifica se essa mudança ainda é válida. O autor escolhe um modelo de domínio rico para concentrar decisões assim perto do estado que elas protegem. Isso facilita testar o comportamento e exige mais cuidado quando formos mapear o modelo para persistência. [ADR sobre modelos de domínio ricos](https://github.com/kgrzybek/modular-monolith-with-ddd/blob/91c8ef24b4cb6ef558c95d8267fa07d68c7059f8/docs/architecture-decision-log/0011-create-rich-domain-models.md) · [Agregado de proposta no projeto original](https://github.com/kgrzybek/modular-monolith-with-ddd/blob/91c8ef24b4cb6ef558c95d8267fa07d68c7059f8/src/Modules/Meetings/Domain/MeetingGroupProposals/MeetingGroupProposal.cs)

## 1. Crie o projeto de domínio e a suíte de testes

Continue na pasta `mymeetings-livro`, com os arquivos do capítulo 4. Use Bash e Docker. O SDK cria os projetos com as permissões do seu usuário. O projeto de testes referencia Domain para chamar as mesmas operações que Application chamará depois.

```bash
docker run --rm \
  --user "$(id -u):$(id -g)" \
  --env DOTNET_CLI_HOME=/tmp/mymeetings-dotnet \
  --mount "type=bind,source=$PWD,target=/workspace" \
  --workdir /workspace \
  mcr.microsoft.com/dotnet/sdk:10.0.405 sh -ec '
    domain=src/Modules/Meetings/MyMeetings.Meetings.Domain
    tests=tests/MyMeetings.Meetings.Domain.Tests

    dotnet new classlib --name MyMeetings.Meetings.Domain \
      --output "$domain" --framework net10.0 --no-restore
    rm "$domain/Class1.cs"
    mkdir -p "$domain/MeetingGroupProposals" "$tests"
  '
```

Crie `tests/MyMeetings.Meetings.Domain.Tests/MyMeetings.Meetings.Domain.Tests.csproj`.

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
    <ProjectReference Include="../../src/Modules/Meetings/MyMeetings.Meetings.Domain/MyMeetings.Meetings.Domain.csproj" />
  </ItemGroup>
</Project>
```

O NUnit oferece os atributos e as asserções. O adaptador conecta esses testes ao executor que o `dotnet test` usa. O código do agregado usa apenas a biblioteca padrão do .NET. [Documentação do adaptador do NUnit](https://docs.nunit.org/articles/vs-test-adapter/Index.html)

Adicione os dois projetos à solução.

```bash
docker run --rm \
  --user "$(id -u):$(id -g)" \
  --env DOTNET_CLI_HOME=/tmp/mymeetings-dotnet \
  --mount "type=bind,source=$PWD,target=/workspace" \
  --workdir /workspace \
  mcr.microsoft.com/dotnet/sdk:10.0.405 dotnet sln MyMeetings.slnx add \
    src/Modules/Meetings/MyMeetings.Meetings.Domain \
    tests/MyMeetings.Meetings.Domain.Tests
```

No `Dockerfile` da raiz, substitua o `RUN dotnet restore MyMeetings.slnx -p:NuGetAuditMode=all` pelas duas linhas abaixo. A solução agrupa projetos para trabalhar no código. O build das imagens restaura os dois executáveis que publica e as referências que eles usam. Nesta etapa o domínio é exercitado pelo projeto de testes. A API chegará a ele por Application no capítulo seguinte.

```dockerfile
RUN dotnet restore src/MyMeetings.Api -p:NuGetAuditMode=all
RUN dotnet restore src/MyMeetings.DatabaseMigrator -p:NuGetAuditMode=all
```

## 2. Dê um tipo a cada identidade

Dois membros podem propor grupos com o mesmo nome e na mesma cidade. A identidade indica qual proposta estamos acompanhando. Ela também permite acompanhar a mesma proposta antes e depois da decisão. O ID do autor responde outra pergunta, quem a enviou. Os dois valores usam `Guid`, mas estão em tipos diferentes. Com isso o compilador consegue apontar uma troca acidental entre os dois.

Crie os arquivos C# das próximas duas seções dentro de `src/Modules/Meetings/MyMeetings.Meetings.Domain/MeetingGroupProposals/`.

Em `MeetingGroupProposalId.cs`, escreva o tipo da proposta.

```csharp
namespace MyMeetings.Meetings.Domain.MeetingGroupProposals;

public sealed record MeetingGroupProposalId
{
    public Guid Value { get; }

    public MeetingGroupProposalId(Guid value)
    {
        if (value == Guid.Empty)
        {
            throw new ArgumentException("O ID da proposta é obrigatório.", nameof(value));
        }

        Value = value;
    }
}
```

Em `MemberId.cs`, escreva o tipo do membro.

```csharp
namespace MyMeetings.Meetings.Domain.MeetingGroupProposals;

public sealed record MemberId
{
    public Guid Value { get; }

    public MemberId(Guid value)
    {
        if (value == Guid.Empty)
        {
            throw new ArgumentException("O ID do membro é obrigatório.", nameof(value));
        }

        Value = value;
    }
}
```

Um `record` com propriedades somente de leitura oferece igualdade por valor e impede atribuições externas a essas propriedades. Dois `MeetingGroupProposalId` que carregam o mesmo `Guid` representam a mesma identidade, mesmo que tenham sido construídos separadamente. A proposta em si continua sendo uma entidade. Para reconhecer uma proposta já conhecida, compare seu `Id`. O tipo do identificador descreve a identidade e pode ser comparado por valor. [Records em C#](https://learn.microsoft.com/dotnet/csharp/fundamentals/types/records)

## 3. Trate a localização como um valor

`Recife` e `BR` descrevem uma localização no contexto da proposta. Se outra proposta usar os mesmos valores, as duas podem compartilhar a mesma localização conceitual e ainda são propostas distintas. O próprio construtor pode exigir os dados que tornam a localização utilizável. Crie `MeetingGroupLocation.cs`.

```csharp
namespace MyMeetings.Meetings.Domain.MeetingGroupProposals;

public sealed record MeetingGroupLocation
{
    public string City { get; }
    public string CountryCode { get; }

    public MeetingGroupLocation(string city, string countryCode)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(city);
        ArgumentException.ThrowIfNullOrWhiteSpace(countryCode);

        var normalizedCode = countryCode.Trim().ToUpperInvariant();
        if (normalizedCode.Length != 2 || normalizedCode.Any(letter => letter is < 'A' or > 'Z'))
        {
            throw new ArgumentException(
                "Use duas letras ASCII no código do país.", nameof(countryCode));
        }

        City = city.Trim();
        CountryCode = normalizedCode;
    }
}
```

A localização é um *value object*. Sua igualdade depende de cidade e país. Duas instâncias criadas com `(" Recife ", "br")` e `("Recife", "BR")` têm os mesmos valores depois da normalização. A validação do país cobre o formato do código. Verificar se o código consta no catálogo de países exigirá dados de referência. [Value objects em .NET](https://learn.microsoft.com/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/implement-value-objects)

## 4. Modele a transição em Meetings

Crie `MeetingGroupProposalStatus.cs`.

```csharp
namespace MyMeetings.Meetings.Domain.MeetingGroupProposals;

public enum MeetingGroupProposalStatus
{
    InVerification,
    Accepted,
}
```

O projeto original usa um *value object* para representar o estado. Nesta etapa usamos um `enum` para dar nome às duas situações desta parte do fluxo. A regra da transição fica no agregado. Assim, acrescentar um estado no futuro exigirá decidir explicitamente de quais situações se pode chegar a ele.

| Estado atual | Operação em Meetings | Resultado |
| --- | --- | --- |
| Proposta ainda inexistente | `ProposeNew` | Cria uma identidade e inicia em `InVerification`. |
| `InVerification` | `Accept` | Aplica a aprovação e muda para `Accepted`. |
| `Accepted` | `Accept` | A operação lança uma exceção e o estado segue `Accepted`. |

Crie `MeetingGroupProposal.cs`.

```csharp
namespace MyMeetings.Meetings.Domain.MeetingGroupProposals;

public sealed class MeetingGroupProposal
{
    public MeetingGroupProposalId Id { get; }
    public MemberId ProposedBy { get; }
    public string Name { get; }
    public string? Description { get; }
    public MeetingGroupLocation Location { get; }
    public DateTimeOffset ProposedAt { get; }
    public MeetingGroupProposalStatus Status { get; private set; }

    private MeetingGroupProposal(
        MeetingGroupProposalId id,
        MemberId proposedBy,
        string name,
        string? description,
        MeetingGroupLocation location,
        DateTimeOffset proposedAt)
    {
        Id = id;
        ProposedBy = proposedBy;
        Name = name;
        Description = description;
        Location = location;
        ProposedAt = proposedAt;
        Status = MeetingGroupProposalStatus.InVerification;
    }

    public static MeetingGroupProposal ProposeNew(
        string name,
        string? description,
        MeetingGroupLocation location,
        MemberId proposedBy,
        DateTimeOffset proposedAt)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(location);
        ArgumentNullException.ThrowIfNull(proposedBy);

        return new MeetingGroupProposal(
            new MeetingGroupProposalId(Guid.NewGuid()),
            proposedBy,
            name.Trim(),
            description?.Trim(),
            location,
            proposedAt.ToUniversalTime());
    }

    public void Accept()
    {
        if (Status != MeetingGroupProposalStatus.InVerification)
        {
            throw new InvalidOperationException(
                "A aprovação só pode ser aplicada a uma proposta em avaliação.");
        }

        Status = MeetingGroupProposalStatus.Accepted;
    }
}
```

O construtor privado concentra a inicialização. Quem chama `ProposeNew` informa a hora da operação, e o agregado a guarda em UTC. Nos testes isso permite fixar um instante. No caso de uso real, Application poderá obter essa hora de um relógio. `Status` tem um *setter* privado, então mudar a situação da proposta passa pelo método que conhece a regra.

A permissão para moderar será verificada antes da decisão em Administration. A regra em `Accept` protege a proposta em Meetings ao aplicar a decisão recebida. Quando a mensagem chegar novamente, a infraestrutura de entrega deverá reconhecer sua identidade e evitar executá-la pela segunda vez. Este capítulo testa duas chamadas ao mesmo objeto em memória. A deduplicação da inbox e a concorrência entre transações serão verificadas quando tivermos persistência e entrega de eventos.

## A cidade se repete. O pedido, não

Monte duas propostas com números diferentes e dê às duas a localização Recife, BR. Se você trocar uma dessas localizações por outra com os mesmos valores, que informação de negócio muda? Nenhuma. Agora troque o identificador da proposta que recebe a aprovação. Você acabou de mudar o grupo que poderá nascer.

Escreva no teste três expectativas. As localizações são equivalentes. A primeira proposta está aceita. A segunda continua em análise. Tente aceitar a primeira outra vez e compare seu estado antes e depois da recusa. É assim que uma regra protegida pelo próprio objeto se torna observável.

A página ainda pode devolver `[]`. Até aqui a regra vive nos objetos criados pelo teste. A entrada HTTP que devolvia a lista vazia ainda precisa ser ligada a um lugar onde as propostas fiquem guardadas.

## 5. Escreva os testes de domínio

Crie `tests/MyMeetings.Meetings.Domain.Tests/MeetingGroupProposalTests.cs`.

```csharp
using MyMeetings.Meetings.Domain.MeetingGroupProposals;
using NUnit.Framework;

namespace MyMeetings.Meetings.Domain.Tests;

public sealed class MeetingGroupProposalTests
{
    private static readonly MemberId Author =
        new(Guid.Parse("11d61a17-6de7-4f8f-aa56-c7a85366e086"));

    private static readonly DateTimeOffset ProposedAt =
        new(2026, 12, 15, 18, 0, 0, TimeSpan.FromHours(-3));

    [Test]
    public void Nova_proposta_inicia_em_avaliacao_e_registra_hora_em_utc()
    {
        var proposal = Propose();

        Assert.That(proposal.ProposedBy, Is.EqualTo(Author));
        Assert.That(proposal.Status, Is.EqualTo(MeetingGroupProposalStatus.InVerification));
        Assert.That(proposal.ProposedAt.Offset, Is.EqualTo(TimeSpan.Zero));
        Assert.That(proposal.ProposedAt.Hour, Is.EqualTo(21));
    }

    [Test]
    public void Propostas_com_os_mesmos_dados_tem_identidades_distintas()
    {
        Assert.That(Propose().Id, Is.Not.EqualTo(Propose().Id));
    }

    [Test]
    public void Identidades_de_proposta_com_o_mesmo_guid_sao_iguais()
    {
        var id = Propose().Id;

        Assert.That(new MeetingGroupProposalId(id.Value), Is.EqualTo(id));
    }

    [Test]
    public void Identificadores_recusam_guid_vazio()
    {
        Assert.Throws<ArgumentException>(() => new MeetingGroupProposalId(Guid.Empty));
        Assert.Throws<ArgumentException>(() => new MemberId(Guid.Empty));
    }

    [Test]
    public void Localizacoes_com_os_mesmos_valores_normalizados_sao_iguais()
    {
        var location = new MeetingGroupLocation(" Recife ", "br");

        Assert.That(location, Is.EqualTo(new MeetingGroupLocation("Recife", "BR")));
        Assert.That(location, Is.Not.EqualTo(new MeetingGroupLocation("Recife", "PT")));
    }

    [TestCase("", "BR")]
    [TestCase("Recife", "BR1")]
    [TestCase("Recife", "B1")]
    public void Localizacao_recusa_valor_invalido(string city, string countryCode)
    {
        Assert.Throws<ArgumentException>(() => new MeetingGroupLocation(city, countryCode));
    }

    [Test]
    public void Primeira_aprovacao_muda_o_estado_e_preserva_a_identidade()
    {
        var proposal = Propose();
        var id = proposal.Id;

        proposal.Accept();

        Assert.That(proposal.Status, Is.EqualTo(MeetingGroupProposalStatus.Accepted));
        Assert.That(proposal.Id, Is.EqualTo(id));
    }

    [Test]
    public void Segunda_aprovacao_e_recusada()
    {
        var proposal = Propose();
        proposal.Accept();

        Assert.Throws<InvalidOperationException>(() => proposal.Accept());

        Assert.That(proposal.Status, Is.EqualTo(MeetingGroupProposalStatus.Accepted));
    }

    private static MeetingGroupProposal Propose() =>
        MeetingGroupProposal.ProposeNew(
            "Arquitetura no Recife",
            "Conversas sobre design de software.",
            new MeetingGroupLocation("Recife", "BR"),
            Author,
            ProposedAt);
}
```

Em `Segunda_aprovacao_e_recusada`, a primeira chamada prepara o estado `Accepted`. A função entregue ao `Assert.Throws` contém apenas a segunda chamada. Dessa forma o teste verifica qual operação deve falhar. A última asserção observa o estado após a recusa. [Assert.Throws no NUnit](https://docs.nunit.org/articles/nunit/writing-tests/assertions/classic-assertions/Assert.Throws.html)

## Exercícios

### Exercício 1 · Rode a suíte e retire a proteção em uma cópia

Na raiz da solução, rode o bloco. O Docker monta o seu projeto em modo somente leitura. O primeiro teste usa uma cópia fiel. A edição do segundo teste fica no container descartável.

```bash
docker run --rm -i \
  --mount "type=bind,source=$PWD,target=/referencia,readonly" \
  mcr.microsoft.com/dotnet/sdk:10.0.405 bash -se <<'SH'
mkdir -p /tmp/mymeetings
cp -R /referencia/global.json /referencia/src /referencia/tests /tmp/mymeetings/
cd /tmp/mymeetings

suite=tests/MyMeetings.Meetings.Domain.Tests
dotnet test "$suite" --configuration Release -p:NuGetAuditMode=all

agregado=src/Modules/Meetings/MyMeetings.Meetings.Domain/MeetingGroupProposals/MeetingGroupProposal.cs
sed '/if (Status != MeetingGroupProposalStatus.InVerification)/,+5d' "$agregado" > "$agregado.tmp"
mv "$agregado.tmp" "$agregado"

if dotnet test "$suite" --configuration Release --no-restore \
    --filter 'FullyQualifiedName~Segunda_aprovacao_e_recusada' > /tmp/sem-regra.log 2>&1; then
  printf '%s\n' 'O teste deixou a segunda aprovação passar.'
  exit 1
fi

cat /tmp/sem-regra.log
grep -Fq 'Failed Segunda_aprovacao_e_recusada' /tmp/sem-regra.log
grep -Eq 'But was:[[:space:]]+null' /tmp/sem-regra.log
SH
```

Espere dez casos passando na primeira execução, pois o NUnit executa cada `TestCase` separadamente. Na segunda, o cenário selecionado falha porque a chamada já não lança a exceção esperada. Mesmo que o estado final continue `Accepted`, o teste detecta a diferença. Pense em uma etapa futura em que cada aplicação bem-sucedida gera um evento. Olhar só para o estado final deixaria passar a segunda geração.

### Exercício 2 · Confira o contrato HTTP da etapa anterior

Execute na mesma pasta. O Compose publica a API em Release e prepara o PostgreSQL, como no capítulo 4.

```bash
export BASE_URL="http://127.0.0.1:${MYMEETINGS_HTTP_PORT:-5084}"

docker compose up -d --build
PRONTA="$(./m curl -fsS --retry 12 --retry-all-errors --retry-delay 1 \
  --max-time 5 "$BASE_URL/health/ready")"
(
  set -e
  trap 'echo "Confira o resultado e a etapa anterior." >&2' ERR
  test "$PRONTA" = Healthy
)

PROPOSTAS="$(./m curl -fsS "$BASE_URL/api/meetings/meetingGroupProposals")"
(
  set -e
  trap 'echo "Confira o resultado e a etapa anterior." >&2' ERR
  test "$PROPOSTAS" = '[]'
  printf '%s\n' "$PRONTA" "$PROPOSTAS"
)
```

O resultado esperado é `Healthy` e `[]`. O agregado tem comportamento próprio e será usado quando o caso de uso de criação entrar em Application. Ao terminar, encerre o ambiente com `docker compose down`. No [próximo capítulo](06%20-%20Separe%20escrita%20e%20leitura%20com%20CQRS.md) a fachada vai separar o comando que recebe a proposta da consulta que a lista.
