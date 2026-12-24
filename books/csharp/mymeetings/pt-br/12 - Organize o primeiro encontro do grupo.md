# 12. Organize o primeiro encontro do grupo

Lia quer marcar uma conversa hoje às oito da noite. Rui está em outro fuso. Se ele ler “20 horas” na página, chegará no mesmo instante que Lia?

## Mapa do capítulo

- Ler o quadro de Event Storming e localizar o comando que organiza um encontro.
- Usar a identidade da sessão e a autoria do grupo para decidir quem pode agendar.
- Modelar o intervalo do encontro com `DateTimeOffset`, `MeetingTerm` e um relógio explícito.
- Persistir o encontro em PostgreSQL e consultar a agenda pelo ID do grupo.
- Testar no Docker a organização, as recusas e a leitura da agenda após recriar a API.

## O grupo de Lia já pode marcar um encontro

No [capítulo 11](11%20-%20Publique%20o%20grupo%20no%20cat%C3%A1logo.md), a aprovação passou a criar um grupo no catálogo. Lia agora quer organizar uma conversa de duas horas. Para marcar a data, ela precisa indicar quando o encontro começa e termina. O MyMeetings precisa saber quem enviou o pedido, a qual grupo ele pertence e se os horários formam um intervalo válido.

![Quadro original de Event Storming do fluxo de organização de um encontro.](imagens/organizacao-do-encontro.jpg)

*Figura 1. Quadro de Event Storming da organização de um encontro. Kamil Grzybek, licença MIT.*

Procure no quadro quem inicia a organização e o fato que aparece depois dela. Leia o comando como um pedido que pode ser recusado. Depois da gravação, a agenda passa a mostrar o encontro. O projeto do autor continua o fluxo com regras de anfitriões, inscrições e elegibilidade do grupo. Nesta etapa vamos implementar o agendamento e a agenda. As regras de inscrição entram depois, quando já houver um encontro ao qual alguém possa se inscrever. [Event Storming no projeto original](https://github.com/kgrzybek/modular-monolith-with-ddd/blob/91c8ef24b4cb6ef558c95d8267fa07d68c7059f8/README.md#23-event-storming) · [Modelo de domínio no projeto original](https://github.com/kgrzybek/modular-monolith-with-ddd/blob/91c8ef24b4cb6ef558c95d8267fa07d68c7059f8/README.md#35-domain-model-principles-and-attributes)

## 1. Descubra a permissão no próprio grupo

Desde o capítulo 10, a sessão identifica a conta. O ID do grupo vem da URL. O controller cria um `ScheduleMeetingCommand` com os dois IDs e os dados do encontro. O corpo do pedido só precisa de `title`, `startsAt` e `endsAt`. Mesmo que um cliente envie um `organizerId` extra, o controller usa o identificador da sessão.

A autorização tem duas perguntas. O ASP.NET Core verifica se existe uma sessão válida. O domínio de Meetings verifica se aquela conta criou o grupo. No projeto original, quem cria um grupo recebe o papel de `Organizer` dentro daquele grupo. Como a associação de outros organizadores ainda será modelada, o exercício usa `CreatedBy` para representar a primeira pessoa responsável. A permissão de aprovar em Administration tem outro alcance. Mesmo a moderadora que aprovou a proposta recebe `403` ao tentar agendar um encontro de Lia. [Implementação original de `MeetingGroup`](https://github.com/kgrzybek/modular-monolith-with-ddd/blob/91c8ef24b4cb6ef558c95d8267fa07d68c7059f8/src/Modules/Meetings/Domain/MeetingGroups/MeetingGroup.cs)

`ScheduleMeetingHandler` carrega o grupo por ID. O `Restore` reconstitui o objeto com a identidade e a autoria já gravadas. Em `MeetingGroup.OrganizeMeeting`, a regra usa o autor reconstituído do banco.

```csharp
if (actor != CreatedBy)
{
    throw new UnauthorizedAccessException("Somente quem criou o grupo pode organizar este encontro.");
}
```

O alcance da permissão é o recurso. Uma mesma conta pode organizar o grupo que criou e apenas consultar a agenda de outro. Essa regra cabe no módulo porque depende de seus dados. O host HTTP só adapta a identidade do pedido e converte a recusa em `403`.

## Congele o relógio antes de culpar a permissão

Imagine que o relógio da aplicação marque 18h em Recife. Faça os três pedidos como Lia, dona do grupo. No primeiro, escolha das 18h às 19h. O início já chegou. No segundo, escolha das 20h às 20h. O início ainda é futuro, mas a conversa não tem duração. Os dois devem ser recusados com `422` por razões diferentes.

No terceiro pedido, use das 20h às 21h com o deslocamento `-03:00`, em uma data escolhida para o teste. O início equivale a 23h em UTC. A resposta `201` mostra que esse intervalo passou. Agora troque apenas a conta pela de Rui e mantenha a proteção da sessão dele. A recusa `403` isola a permissão para agendar. Se você também mudasse a hora, qual regra estaria testando?

## 2. Modele o intervalo e passe o relógio ao domínio

Um pedido envia dois instantes com `Z` ou um offset explícito, por exemplo `2026-12-20T19:00:00-03:00`. Esse valor representa o mesmo instante que `2026-12-20T22:00:00Z`. O contrato exige a indicação porque a mesma hora de parede pode representar instantes diferentes. O laboratório calcula as datas a partir do relógio atual para poder rodar em dias diferentes.

`MeetingTerm` é um *value object*. Seus valores são os dois instantes normalizados em UTC. O fim precisa ser posterior ao início. Já “só é possível agendar um encontro no futuro” é uma regra da operação de agendar. Um intervalo antigo pode continuar válido para o histórico. A regra recebe `now` do `TimeProvider` e recusa um início igual ou anterior a esse instante.

```csharp
var term = new MeetingTerm(startsAt, endsAt);
if (term.StartsAt <= now)
{
    throw new ArgumentException("O encontro precisa começar no futuro.");
}

return new Meeting(Id, actor, trimmedTitle, term);
```

O handler chama `clock.GetUtcNow()` e entrega o valor ao agregado. Os testes unitários passam um instante fixo e podem verificar exatamente o limite `startsAt == now`. O PostgreSQL grava os instantes em `timestamptz`. Ele guarda o instante e pode exibi-lo em um fuso escolhido na consulta. Se uma interface precisar preservar a zona civil do encontro, como `America/Recife`, essa informação será um campo próprio. [TimeProvider no .NET 10](https://learn.microsoft.com/en-us/dotnet/api/system.timeprovider?view=net-10.0) · [Tipos de data e hora no PostgreSQL 18](https://www.postgresql.org/docs/18/datatype-datetime.html)

## 3. Persista o encontro e consulte a agenda

Faça uma previsão antes de salvar. Se Lia agendar das 19h às 21h em Recife, em que dia termina o encontro em UTC? Com o deslocamento de três horas para trás em relação a UTC, a agenda deve guardar 22h do mesmo dia e 0h do dia seguinte. Confira também a diferença de duas horas. Se o código usar o início duas vezes, até uma consulta que encontrou o título certo vai descrever a duração errada. Na referência modernizada, o teste verifica o fim após a criação e outra vez após a edição. No Encontros desta aula, confira o intervalo gravado após recriar a API.

O encontro recebe identidade própria e referencia o grupo. A migration `006_create_meetings.sql` acrescenta `meetings.meetings`. A chave estrangeira exige um grupo existente, e `CHECK (ends_at > starts_at)` defende a ordem do intervalo inclusive numa escrita direta no banco. A validação de futuro fica no comando de agendamento. Com o tempo, todos os encontros válidos terminam no passado. [Restrições no PostgreSQL 18](https://www.postgresql.org/docs/18/ddl-constraints.html)

Nesta etapa a autoria do grupo é fixa. A consulta que carrega o grupo decide a permissão e um único `INSERT` persiste o encontro. Quando houver mudanças nos organizadores, a escrita e a verificação da permissão precisarão lidar com a possibilidade de uma revogação concorrente. O fluxo deste capítulo permanece em Meetings e devolve `201` assim que o `INSERT` termina. A aprovação que originou o grupo continua chegando por outbox e inbox, entre módulos.

O `GET /api/meetings/meetingGroups/{groupId}/meetings` usa `LEFT JOIN`. O grupo existente com zero encontros resulta em `200` e `[]`. Se o grupo não existir, a consulta retorna zero linhas e a API responde `404`. O índice em `(group_id, starts_at, id)` acompanha o filtro e a ordenação. Nos empates de horário, o ID mantém a ordem previsível. A resposta usa um DTO com o título e o intervalo da agenda. O ID da conta que organizou o encontro fica no banco.

| Requisição | Resultado esperado |
| --- | --- |
| `GET` sem sessão | `401` |
| `GET` de um grupo existente, com sessão | `200`, com a agenda daquele grupo |
| `GET` ou `POST` de um grupo inexistente, com sessão e dados válidos | `404` |
| `POST` de outro membro ou da moderadora, com sessão e token antiforgery válidos | `403` |
| `POST` sem token antiforgery ou com data sem offset explícito | `400` |
| `POST` do organizador com início passado, fim inválido ou título longo demais | `422` |
| `POST` do organizador com título e intervalo válidos | `201`, com o encontro criado |

## Exercício 1 · Mantenha o catálogo ao adicionar a agenda

Continue com os arquivos do capítulo 11 na pasta `mymeetings-livro`. Use o mesmo terminal Bash para os blocos, com Docker com Compose. O roteiro começa com um projeto Compose descartável e usa portas locais automáticas. O nome inclui o prefixo exigido pelo roteiro de reentrega do capítulo 11. Abra a etapa anterior e deixe o roteiro criar um grupo antes de acrescentar a migration da agenda.

```bash
COMPOSE_PROJECT_NAME="mymeetings-cap10-ensaio-cap11-cap12-$(./m hex 5)" || exit 1
export COMPOSE_PROJECT_NAME
export COMPOSE_FILE=compose.yaml
export MYMEETINGS_HTTP_PORT=0
export MYMEETINGS_MAIL_PORT=0
export MYMEETINGS_WORKER_MODE=all

docker compose up -d --build
./m lab scripts/check-meeting-group-catalog.py

query_db() {
  docker compose exec -T postgres sh -ec '
    exec psql -X -v ON_ERROR_STOP=1 -At -U "$POSTGRES_USER" -d "$POSTGRES_DB" "$@"
  ' psql "$@"
}

BANCO="$(docker compose ps -q postgres)"
GRUPOS_ANTES="$(query_db -c 'SELECT id, proposal_id, created_by FROM meetings.meetinggroups ORDER BY id;')"
HISTORICO_ANTES="$(query_db -c 'SELECT scriptname, applied FROM app.migrationsjournal ORDER BY scriptname;')"
(
  set -e
  trap 'echo "Confira o banco e o histórico de migrações." >&2' ERR
  test -n "$BANCO"
  test -n "$GRUPOS_ANTES"
  test "$(printf '%s\n' "$HISTORICO_ANTES" | wc -l | tr -d '[:space:]')" = 5
)
```

Baixe o [anexo incremental do capítulo 12](arquivos/mymeetings-capitulo-12-encontros.tar.gz) ao lado de `MyMeetings.slnx`. O anexo acrescenta `Meeting`, `MeetingTerm`, o caso de uso de agendamento, o adaptador PostgreSQL, as entradas HTTP e os testes. Aplique os arquivos e acompanhe a passagem de cinco para seis migrations no mesmo banco.

```bash
./m tar -tzf mymeetings-capitulo-12-encontros.tar.gz
./m tar -xzf mymeetings-capitulo-12-encontros.tar.gz

docker compose stop api
docker compose up -d --build
HISTORICO_DEPOIS="$(query_db -c 'SELECT scriptname, applied FROM app.migrationsjournal ORDER BY scriptname;')"
(
  set -e
  trap 'echo "Confira o banco e o histórico de migrações." >&2' ERR
  test "$(docker compose ps -q postgres)" = "$BANCO"
  test "$(query_db -c 'SELECT id, proposal_id, created_by FROM meetings.meetinggroups ORDER BY id;')" = "$GRUPOS_ANTES"
  test "$(printf '%s\n' "$HISTORICO_DEPOIS" | head -n 5)" = "$HISTORICO_ANTES"
  test "$(printf '%s\n' "$HISTORICO_DEPOIS" | wc -l | tr -d '[:space:]')" = 6
  test "$(query_db -c 'SELECT count(*) FROM meetings.meetings;')" = 0
  printf '%s\n' "$HISTORICO_DEPOIS"
)
```

## Exercício 2 · Organize e consulte o encontro com contas diferentes

O roteiro cria dois grupos aprovados e usa contas confirmadas pelo Mailpit. A outra participante consegue ler a agenda de Lia, mas recebe `403` quando tenta agendar ali. O teste tenta enviar o ID de Lia no corpo do pedido e confirma que o servidor usa a conta que realmente enviou o comando. A moderadora também recebe `403`. Depois das recusas, o roteiro confirma no PostgreSQL que a agenda ainda está vazia. Por fim agenda um encontro com horários em `-03:00`, confere a resposta UTC, o vínculo com o grupo e a persistência após recriar a API.

```bash
./m lab scripts/check-meeting-schedule.py
query_db -c 'SELECT title, starts_at, ends_at FROM meetings.meetings ORDER BY starts_at, id;'
docker compose run --rm --no-deps migrator
(
  set -e
  trap 'echo "Confira o banco e o histórico de migrações." >&2' ERR
  test "$(query_db -c 'SELECT scriptname, applied FROM app.migrationsjournal ORDER BY scriptname;')" = "$HISTORICO_DEPOIS"
)
```

## Exercício 3 · Teste as fronteiras do intervalo

Rode os testes em Release usando o SDK do Docker. Nos testes de domínio, procure os casos em que o início é igual ao relógio e em que o fim é igual ao início. Ambos são recusados por motivos diferentes. Os testes de infraestrutura continuam cobrindo o pipeline de propostas.

```bash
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
docker compose down
```

Espere 20 testes de domínio e três de infraestrutura. No [próximo capítulo](13%20-%20Abra%20as%20inscri%C3%A7%C3%B5es%20e%20proteja%20a%20%C3%BAltima%20vaga.md), vamos abrir as inscrições para um encontro, modelar a capacidade e decidir o que acontece quando duas pessoas disputam a última vaga.
