# 3. Desenhe as fronteiras do monólito modular

A pessoa que modera quer saber onde aprovar o grupo. Quem mantém o site quer saber o que precisa voltar a funcionar quando a página sai do ar. Você mostraria o mesmo desenho às duas?

## Mapa do capítulo

- Usar os quatro níveis do modelo C4 para localizar pessoas, aplicações, módulos e código.
- Relacionar o fluxo de proposta do capítulo 2 aos componentes do MyMeetings.
- Adaptar a visão de containers do autor para .NET 10, PostgreSQL 18 e a interface atual.
- Comparar a arquitetura com os serviços do Docker Compose e testar fronteiras de dados e de código.

No [capítulo 2](02%20-%20Modele%20a%20proposta%20com%20Event%20Storming.md), acompanhamos a proposta de Lia em ordem de acontecimentos. Event Storming ajudou a descobrir o que acontece e quem decide. O C4 acrescenta outra pergunta. Onde vivem essas responsabilidades no sistema?

Imagine explicar uma aprovação a três pessoas. A pessoa de produto precisa identificar quem propõe e quem modera. A pessoa responsável pela operação precisa saber quais aplicações executam o fluxo e de que banco dependem. Quem vai escrever a regra precisa encontrar o módulo e o ponto do código que a protege. Os níveis do C4 permitem dar a cada conversa a profundidade adequada. [Os níveis do modelo C4](https://c4model.com/diagrams) · [Os diagramas no projeto original](https://github.com/kgrzybek/modular-monolith-with-ddd/blob/91c8ef24b4cb6ef558c95d8267fa07d68c7059f8/README.md#30-c4-model)

## 1. C1 · Quem usa o sistema?

![Contexto do MyMeetings em português. O membro e a pessoa administradora interagem com o sistema, que se relaciona com serviços externos de e-mail e pagamento.](imagens/c4-contexto.png)

*Figura 1. Contexto do sistema. Versão em português baseada no C4 de Kamil Grzybek, licença MIT.*

O membro usa o MyMeetings para propor grupos e participar de encontros. Uma pessoa com permissão de moderação avalia as propostas. O serviço de e-mail e o provedor de pagamentos aparecem fora do sistema. Neste recorte do fluxo, o e-mail atende à confirmação da conta, e a decisão de publicar um grupo continua dentro do MyMeetings. Os detalhes de SMTP, pagamentos, PostgreSQL e classes C# aparecem quando a pergunta exige abrir alguma das caixas.

Comece por uma decisão do capítulo anterior. Se a proposta de Lia já chegou à pauta, quem pode aprová-la? No C1, procure o papel que assume essa ação. Para descobrir o código que valida a permissão, é preciso aumentar o zoom.

## 2. C2 · Quais aplicações e dados fazem o sistema funcionar?

![C2 original. Membro e administrador usam uma SPA React. Ela chama a API .NET, que persiste dados em SQL Server e se comunica com serviços externos.](imagens/c4-containers.png)

*Figura 2. Visão de containers original. Kamil Grzybek, licença MIT.*

Para o C4, um *container* é uma aplicação executável ou um armazenamento de dados. Um banco pode ser uma caixa no desenho. Um container Docker é uma instância isolada usada para executar uma imagem. A relação entre essas duas ideias depende da forma de deploy. Na figura do autor, React, API e SQL Server identificam unidades da arquitetura daquele projeto. A interface é uma caixa própria e a persistência fica conectada à API. [Containers no C4](https://c4model.com/abstractions/container)

![C2 adaptado ao fluxo de grupos. Membro e moderador usam a aplicação TanStack Start e SolidJS. O servidor web chama a API .NET 10. A API usa PostgreSQL 18 e envia e-mail ao Mailpit no laboratório.](imagens/c4-containers-atual.png)

*Figura 3. Adaptação da Tucanuvem para a proposta de grupo com as tecnologias desta edição. Baseada no C4 de Kamil Grzybek, licença MIT.*

A aplicação web atual usa TanStack Start com SolidJS e renderização no servidor. Ela chama a API em ASP.NET Core sobre .NET 10 LTS. O OpenAPI descreve o contrato HTTP, e o Orval gera código de cliente a partir desse contrato. O PostgreSQL 18 recebe os dados por meio da API. No ambiente local, o Mailpit recebe os e-mails enviados via SMTP. O desenho acompanha o produto atualizado. A interface e o e-mail entram mais adiante na construção.

O laboratório do capítulo 1 já permite conferir outro recorte, o de execução. O serviço `api` hospeda o backend e publica seu endereço HTTP. O serviço `postgres` hospeda o banco na rede do Compose. O `migrator` é um programa de console executado como tarefa de preparação. O Compose espera sua saída com código zero para iniciar a API. Essa informação explica a ordem da subida. As responsabilidades de Meetings e Administration ficam visíveis quando abrimos a caixa da API.

## 3. C3 · O que existe dentro do backend?

![Componentes originais do backend. A API encaminha trabalho aos módulos. Cada módulo acessa seu schema, e o barramento em memória integra produtores e consumidores de eventos.](imagens/c4-componentes.png)

*Figura 4. Componentes da MyMeetings API. Kamil Grzybek, licença MIT.*

O monólito tem um backend executável. Meetings, Administration e os outros módulos aparecem dentro dele como componentes com responsabilidades próprias. Isso simplifica a publicação do backend e permite evoluir seu código por partes. Em troca, os módulos compartilham o processo, e uma falha desse processo afeta o backend inteiro. O banco também é uma dependência operacional comum. A divisão em schemas dá um lugar aos dados, e as restrições no código e nas permissões dão força à divisão. [ADR do monólito modular](https://github.com/kgrzybek/modular-monolith-with-ddd/blob/91c8ef24b4cb6ef558c95d8267fa07d68c7059f8/docs/architecture-decision-log/0002-use_modular-monolith-system-architecture.md)

Para seguir a proposta, procure três tipos de seta.

| Relação | O que a seta significa no fluxo |
| --- | --- |
| API → fachada de Meetings ou Administration | O host encaminha uma consulta ou um comando ao dono da operação. |
| Módulo → seu schema | O módulo lê e grava os dados pelos quais responde. |
| Meetings ↔ Administration, via eventos | A proposta registrada informa Administration. A aprovação informa Meetings. Cada lado aplica seu próprio efeito. |

A API poderá chamar `IMeetingsModule` para enviar uma proposta e `IAdministrationModule` para encaminhar uma aprovação. A fachada permite ao host chamar uma operação do módulo sem conhecer seus repositórios. O acesso ao repositório é uma decisão interna. No caminho entre os dois módulos, o contrato é um evento de integração. O diagrama geral também contém relações de outros fluxos, como a de Registrations com UserAccess. Aqui vamos examinar a fronteira entre Meetings e Administration. [ADR das fachadas de módulo](https://github.com/kgrzybek/modular-monolith-with-ddd/blob/91c8ef24b4cb6ef558c95d8267fa07d68c7059f8/docs/architecture-decision-log/0006-create-facade-between-api-and-business-module.md)

![Recorte em português das bibliotecas de Meetings e Administration. Cada lado contém Application, Domain e Infrastructure. A dependência para o outro módulo chega aos contratos de IntegrationEvents.](imagens/c4-componentes-dos-modulos.png)

*Figura 5. Meetings e Administration. Recorte em português baseado no C4 de Kamil Grzybek, licença MIT.*

No recorte, **Application** coordena os casos de uso e depende do **Domain**, que contém o comportamento e as regras do negócio. **Infrastructure** conecta as operações a armazenamento, mensageria e processamento em segundo plano. **IntegrationEvents** expõe os contratos que outro módulo precisa conhecer. Separar por assemblies permite que `internal` esconda detalhes do restante da solução. Também dá aos testes de arquitetura uma forma concreta de verificar quais projetos dependem de quais outros. [Estrutura de um módulo no projeto original](https://github.com/kgrzybek/modular-monolith-with-ddd/blob/91c8ef24b4cb6ef558c95d8267fa07d68c7059f8/README.md#32-module-level-view) · [Visibilidade internal em C#](https://learn.microsoft.com/dotnet/csharp/language-reference/keywords/internal)

As faixas amarelas em algumas figuras registram mensagens do renderizador PlantUML do material de origem.

## Uma seta que o compilador não vê

Imagine que Meetings consulte `administration.c4_propostas` diretamente. O projeto C# ainda compila sem referenciar o projeto de Administration. Mesmo assim, renomear uma coluna da moderação agora pode interromper a consulta de Meetings.

Siga o exercício de permissões em duas passagens. Primeiro sublinhe `USAGE` no espaço de nomes e `SELECT` na tabela de Meetings. Esses dois privilégios explicam a leitura. Depois procure uma concessão para Administration e outra para `UPDATE`. Ambas faltam. Por isso a leitura da outra área e a alteração da própria linha são recusadas por motivos diferentes.

O papel restrito existe só durante o exercício. O acesso compartilhado do aplicativo não ganhou automaticamente essa proteção. Se o seu desenho promete isolamento no banco, guarde também a prova com o papel que realmente fará a consulta.

![Lia envia a proposta. Meetings a guarda, Administration decide e Meetings publica o grupo se houver aprovação.](imagens/percurso-03.png)

*Encontros · Tucanuvem. Uma seta que o compilador não vê*

## 4. C4 · Onde vive uma regra?

![Diagrama de código em português do agregado MeetingGroup. O grupo tem identidade e localização, contém membros do grupo e oferece operações para criar encontros e gerenciar participantes.](imagens/c4-codigo-grupo.png)

*Figura 6. Agregado MeetingGroup. Versão em português baseada no C4 de Kamil Grzybek, licença MIT.*

A classe `MeetingGroup` representa o grupo que passa a existir depois da proposta aprovada. No diagrama, procure `CreateBasedOnProposal`. Essa operação pertence a Meetings e trabalha com os dados da proposta. Olhe também a relação com `MeetingGroupMember`. Uma ação como entrar no grupo precisa respeitar o comportamento do agregado, por meio de uma operação do próprio grupo. A proposta ainda em avaliação tem seu próprio modelo. Assim o ciclo de aprovação e o ciclo de vida do grupo ganham lugares distintos no código. [Agregado MeetingGroup no projeto original](https://github.com/kgrzybek/modular-monolith-with-ddd/blob/91c8ef24b4cb6ef558c95d8267fa07d68c7059f8/src/Modules/Meetings/Domain/MeetingGroups/MeetingGroup.cs)

Volte à pergunta de Lia. O C1 identifica quem usa o sistema. O C2 localiza a interface, a API e os dados. O C3 mostra que a decisão e a publicação pertencem a módulos diferentes. O C4 permite localizar as operações que mantêm as regras de cada modelo. O quadro de Event Storming continua útil ao lado deles para entender a sequência no tempo.

## Exercícios

### Exercício 1 · Confira a topologia que já existe

Antes de executar, aponte na figura 3 as caixas que o capítulo 1 já pôs para funcionar. Abra um terminal na pasta `mymeetings-livro`. Os comandos conferem os serviços e o estado da tarefa de migration.

```bash
export BASE_URL="http://127.0.0.1:${MYMEETINGS_HTTP_PORT:-5084}"

docker compose up -d --build
docker compose ps -a

SERVICOS="$(docker compose config --services | LC_ALL=C sort)"
(
  set -e
  trap 'echo "Confira o resultado e a etapa anterior." >&2' ERR
  test "$SERVICOS" = "$(printf 'api\nmigrator\npostgres\n')"
)

MIGRADOR="$(docker compose ps -aq migrator)"
(
  set -e
  trap 'echo "Confira o resultado e a etapa anterior." >&2' ERR
  test -n "$MIGRADOR"
  test "$(docker inspect --format '{{.State.Status}}:{{.State.ExitCode}}' "$MIGRADOR")" = exited:0
)

PRONTA="$(./m curl -fsS --retry 12 --retry-all-errors --retry-delay 1 \
  --max-time 5 "$BASE_URL/health/ready")"
(
  set -e
  trap 'echo "Confira o resultado e a etapa anterior." >&2' ERR
  test "$PRONTA" = Healthy
  printf '%s\n' "$SERVICOS" "$PRONTA"
)
```

Você deve encontrar `api`, `migrator`, `postgres` e a resposta `Healthy`. A API e o banco correspondem a duas caixas da figura 3. O `migrator` faz parte da operação do ambiente. Meetings e Administration pertencem à caixa da API, mesmo que futuramente tenham seus próprios assemblies e schemas.

### Exercício 2 · Experimente uma fronteira de escrita e leitura no banco

Abra uma transação com duas tabelas de mesmo nome em schemas diferentes. A conta de administração do laboratório prepara o cenário. Após `SET LOCAL ROLE`, o acesso usa um papel de teste com autorização para ler a tabela do lado de Meetings. A transação termina com rollback, inclusive para as tabelas e o papel criados no exercício.

```bash
docker compose exec -T postgres sh -ec '
  exec psql -X -v ON_ERROR_STOP=1 -U "$POSTGRES_USER" -d "$POSTGRES_DB"
' <<'SQL'
BEGIN;

CREATE TABLE meetings.c4_propostas (estado text NOT NULL);
CREATE TABLE administration.c4_propostas (estado text NOT NULL);
INSERT INTO meetings.c4_propostas VALUES ('registrada');
INSERT INTO administration.c4_propostas VALUES ('em_avaliacao');

CREATE ROLE mymeetings_c4_leitor NOLOGIN;
GRANT USAGE ON SCHEMA meetings TO mymeetings_c4_leitor;
GRANT SELECT ON meetings.c4_propostas TO mymeetings_c4_leitor;
SET LOCAL ROLE mymeetings_c4_leitor;

SELECT current_user, estado FROM meetings.c4_propostas;

DO $verificar$
BEGIN
    BEGIN
        PERFORM estado FROM administration.c4_propostas;
        RAISE EXCEPTION 'O papel de Meetings leu a avaliação.';
    EXCEPTION WHEN insufficient_privilege THEN
        RAISE NOTICE 'Leitura de Administration bloqueada.';
    END;

    BEGIN
        UPDATE meetings.c4_propostas SET estado = 'alterada';
        RAISE EXCEPTION 'O papel de leitura alterou a proposta.';
    EXCEPTION WHEN insufficient_privilege THEN
        RAISE NOTICE 'Escrita em Meetings bloqueada para o papel de leitura.';
    END;
END
$verificar$;

RESET ROLE;
ROLLBACK;

SELECT to_regclass('meetings.c4_propostas') IS NULL
   AND to_regclass('administration.c4_propostas') IS NULL
   AND NOT EXISTS (
       SELECT 1 FROM pg_roles WHERE rolname = 'mymeetings_c4_leitor'
   ) AS ambiente_preservado;
SQL
```

A primeira consulta deve mostrar `mymeetings_c4_leitor` e `registrada`. Espere os dois avisos de acesso bloqueado e `t` em `ambiente_preservado`. O PostgreSQL diferencia encontrar um schema de poder agir sobre suas tabelas. Os nomes `meetings.c4_propostas` e `administration.c4_propostas` organizam os objetos. Os privilégios `USAGE` e `SELECT` concedem as ações mostradas no exercício. A API do capítulo 1 usa a conta compartilhada do laboratório. O papel desta experiência ilustra como podemos tornar a fronteira verificável com credenciais e permissões próprias. [Schemas e privilégios no PostgreSQL](https://www.postgresql.org/docs/18/ddl-schemas.html#DDL-SCHEMAS-PRIV)

### Exercício 3 · Abra o contrato e tente acessar a implementação

O próximo bloco cria três projetos descartáveis dentro do SDK .NET 10. Meetings recebe um evento público do assembly de contratos. Depois vamos tentar chamar um tipo interno de Infrastructure. A primeira tentativa falha pela ausência da referência. A segunda falha pela visibilidade do tipo, mesmo após adicionar a referência nesse ambiente descartável.

```bash
docker run --rm -i mcr.microsoft.com/dotnet/sdk:10.0.405 sh -se <<'SH'
mkdir -p /tmp/c4-prova
cd /tmp/c4-prova

dotnet new classlib --name Administration.IntegrationEvents --framework net10.0 --no-restore
dotnet new classlib --name Administration.Infrastructure --framework net10.0 --no-restore
dotnet new console --name Meetings --framework net10.0 --no-restore

cat > Administration.IntegrationEvents/Class1.cs <<'CS'
namespace Administration.IntegrationEvents;

public sealed record ProposalApproved(Guid ProposalId);
CS

cat > Administration.Infrastructure/Class1.cs <<'CS'
namespace Administration.Infrastructure;

internal static class ProposalStore
{
    internal static string ReadDecision() => "aprovada";
}
CS

cat > Meetings/Program.cs <<'CS'
using Administration.IntegrationEvents;

var fact = new ProposalApproved(Guid.NewGuid());
Console.WriteLine($"Evento de aprovação recebido para {fact.ProposalId}");
CS

dotnet add Meetings/Meetings.csproj reference Administration.IntegrationEvents
dotnet run --project Meetings --configuration Release

cat >> Meetings/Program.cs <<'CS'
Console.WriteLine(Administration.Infrastructure.ProposalStore.ReadDecision());
CS

if dotnet build Meetings --configuration Release > /tmp/sem-referencia.log 2>&1; then
  printf '%s\n' 'A compilação deveria exigir uma referência para Infrastructure.'
  exit 1
fi
grep -m 1 'error CS0234' /tmp/sem-referencia.log

dotnet add Meetings/Meetings.csproj reference Administration.Infrastructure
if dotnet build Meetings --configuration Release > /tmp/tipo-interno.log 2>&1; then
  printf '%s\n' 'O tipo interno deveria estar inacessível.'
  exit 1
fi
grep -m 1 'error CS0122' /tmp/tipo-interno.log
SH
```

Verifique a mensagem do evento e os dois erros esperados. O processo termina com sucesso quando encontra exatamente os erros que procurava. O experimento mostra duas camadas de proteção. A referência determina quais assemblies o compilador pode consultar. A visibilidade determina quais tipos e membros ele pode usar. No projeto real, os testes de arquitetura serão responsáveis por detectar a inclusão de uma referência proibida, mesmo quando o código compila sem acessar um tipo interno.

Ao terminar, use `docker compose down` na pasta `mymeetings-livro`. Guarde a figura 5 para o [próximo capítulo](04%20-%20Abra%20a%20primeira%20entrada%20HTTP%20de%20Meetings.md). A primeira entrada HTTP de Meetings vai concretizar a seta da API para a fachada.
