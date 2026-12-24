# 13. Abra as inscrições e proteja a última vaga

Rui e Bia acabaram de ver “uma vaga disponível”. Cada um aperta o botão de inscrição. É possível que os dois tenham lido a verdade e ainda assim apenas um possa entrar?

## Mapa do capítulo

- Ler no quadro de Event Storming a passagem de encontro organizado para participante inscrito.
- Definir a capacidade do encontro e as regras para aceitar uma inscrição.
- Usar a identidade da sessão para repetir uma inscrição com segurança.
- Serializar as tentativas por encontro com uma transação e um bloqueio de linha no PostgreSQL.
- Ver no Docker duas pessoas disputarem a última vaga e conferir o que foi gravado.

## Duas pessoas encontram a mesma vaga

No [capítulo 12](12%20-%20Organize%20o%20primeiro%20encontro%20do%20grupo.md), Lia organizou o primeiro encontro e a agenda mostrou o título e o horário. Agora ela pode informar a capacidade ao agendar. Imagine uma sala com uma vaga restante. Duas pessoas veem a agenda, encontram `availableSeats: 1` e enviam a inscrição quase juntas. A agenda descreve o banco no instante da consulta. A decisão sobre a vaga acontece no comando de inscrição.

![Quadro original de Event Storming da organização do encontro e do fluxo que envolve a participação.](imagens/organizacao-do-encontro.jpg)

*Figura 1. Quadro de Event Storming do encontro. Kamil Grzybek, licença MIT.*

No modelo de Kamil Grzybek, `Meeting.AddAttendee` verifica participação, limites, convidados e outras regras antes de acrescentar um participante. Nossa reconstrução abre a inscrição a qualquer conta confirmada e autenticada, com uma vaga por pessoa. A etapa já permite estudar a mesma pergunta de consistência. Quem pode gravar a próxima inscrição e em que momento sabe que ainda existe espaço? [Domínio de encontros no projeto original](https://github.com/kgrzybek/modular-monolith-with-ddd/tree/91c8ef24b4cb6ef558c95d8267fa07d68c7059f8/src/Modules/Meetings/Domain/Meetings)

## 1. Defina as regras e o contrato HTTP

Quantas vagas ficam livres logo depois de criar um encontro de três lugares? Na referência modernizada, um único anfitrião já ocupa um deles. Se o limite individual permitir um convidado, o próximo participante pode ocupar os dois restantes ao trazê-lo. Com limite de convidados igual a zero, só pode reservar o próprio lugar. No Encontros, organizar e inscrever-se são decisões separadas. A agenda começa com três lugares livres, e a primeira inscrição consome um.

`capacity` é o máximo de inscrições do encontro. O domínio aceita inteiros positivos, e o PostgreSQL exige a mesma condição com `CHECK (capacity > 0)`. O valor padrão é 20 para pedidos de agendamento que omitem o campo. A migration aplica esse mesmo valor aos encontros do capítulo 12. A agenda retorna `capacity` e `availableSeats`, calculado pela diferença entre a capacidade e o número de inscrições gravadas. A hora de início encerra novas inscrições, mesmo que ainda existam vagas livres.

A pessoa envia `PUT /api/meetings/meetingGroups/{groupId}/meetings/{meetingId}/registrations/me`. O recurso `me` representa a inscrição da conta da sessão. A API usa essa identidade e exige o token antiforgery para a escrita. A chave primária `(meeting_id, member_id)` garante uma inscrição por pessoa em cada encontro. A chave estrangeira aponta para o encontro dentro de Meetings. UserAccess autentica a conta. Meetings grava o ID recebido da sessão e usa os próprios dados para decidir a vaga. [Restrições no PostgreSQL 18](https://www.postgresql.org/docs/18/ddl-constraints.html)

| Situação | Resultado |
| --- | --- |
| A conta recebe a vaga pela primeira vez | `201` com o ID do encontro e a data de inscrição |
| A mesma conta repete o pedido | `200` com a inscrição que já existe, inclusive se o encontro lotou ou já começou |
| O encontro está lotado ou já começou e a conta ainda precisa de vaga | `409` com o motivo |
| O encontro não existe naquele grupo | `404` |
| A sessão ou o token antiforgery não é válido | `401` sem sessão ou `400` quando falta a proteção da escrita |

A ordem das regras em `MeetingRegistrationRules` explica por que o retry funciona. A inscrição existente é reconhecida antes do horário e da capacidade. Se a primeira resposta se perder na rede e a pessoa tentar outra vez, ela recebe a mesma data registrada. Ela continua tendo uma vaga. Uma conta nova, por sua vez, não entra após o horário de início nem ultrapassa o limite.

## E se os dois lerem antes de qualquer gravação?

| Rui | Bia |
| --- | --- |
| Lê zero inscrições para uma vaga | Também lê zero |
| Grava seu próprio ID | Grava outro ID para o mesmo encontro |

A chave que impede Rui de se inscrever duas vezes aceita as duas linhas. Cada par de pessoa e encontro é diferente. O erro aparece quando comparamos a soma com a capacidade. Para decidir, os dois pedidos precisam esperar sua vez no mesmo ponto, mesmo que ainda não haja nenhuma inscrição para bloquear.

Agora use a tabela da seção seguinte com Bia vencendo. Compare a conta que recebeu `201` com a gravada. Repita o pedido dela quando o encontro já estiver cheio. A inscrição que ela tem deve voltar com `200` e a data original. Verificar lotação antes de procurar a própria inscrição faria a vencedora acreditar que perdeu a vaga.

## 2. Proteja a decisão no PostgreSQL

Imagine que cada requisição rode uma consulta de contagem, veja uma vaga e siga para inserir. Como são duas pessoas diferentes, `(meeting_id, member_id)` permite as duas linhas. O erro aparece na soma. A unicidade protege a identidade da inscrição. A capacidade depende de coordenar quem avalia e grava as inscrições do mesmo encontro.

O adaptador `PostgresMeetingRegistration` abre uma transação em `ReadCommitted`. O primeiro comando trava a linha do encontro. Essa linha existe mesmo com a agenda vazia e serve de ponto comum a todas as tentativas de inscrição daquele encontro.

```sql
SELECT capacity, starts_at
FROM meetings.meetings
WHERE id = @meeting_id AND group_id = @group_id
FOR UPDATE
```

O adaptador executa o próximo comando **depois de obter o bloqueio**. A consulta conta as inscrições do encontro e procura, no mesmo resultado, a data de uma eventual inscrição da conta atual.

```sql
SELECT count(*), max(registered_at) FILTER (WHERE member_id = @member_id)
FROM meetings.meeting_registrations
WHERE meeting_id = @meeting_id
```

Em `ReadCommitted`, cada comando começa com uma visão nova dos dados já confirmados. Se a segunda transação ficou esperando pela linha, sua contagem começa depois que ela obtém o bloqueio e pode ver a inscrição que a primeira confirmou. Por isso o bloqueio e a contagem estão em dois comandos. Se a primeira transação é desfeita antes de confirmar, a contagem da segunda ainda encontra a vaga. [Isolamento de transações no PostgreSQL 18](https://www.postgresql.org/docs/18/transaction-iso.html#XACT-READ-COMMITTED) · [Bloqueios de linha no PostgreSQL 18](https://www.postgresql.org/docs/18/explicit-locking.html#LOCKING-ROWS)

| Ordem possível | Primeira transação | Segunda transação |
| --- | --- | --- |
| 1 | Trava a linha do encontro. | Pede o bloqueio e espera. |
| 2 | Conta as inscrições e encontra uma vaga. | Continua aguardando. |
| 3 | Grava uma inscrição e confirma a transação. | Obtém o bloqueio. |
| 4 | Responde `201`. | Conta de novo, vê que lotou e responde `409`. |

O `INSERT` e o `COMMIT` acontecem antes da resposta de sucesso. Ao sair sem inserir, o descarte da transação libera o bloqueio. A operação usa a hora atual depois da espera para decidir se o prazo já terminou. Inscrições para outro encontro usam outra linha. A regra depende de que toda operação que muda as vagas siga a mesma coordenação, inclusive o cancelamento que vamos acrescentar na próxima etapa.

## Exercício 1 · Evolua o encontro que já existe

Continue na pasta `mymeetings-livro` com os arquivos do capítulo 12. Use o mesmo Bash nos blocos, com Docker com Compose. O roteiro abre um ambiente descartável e roda o exercício do capítulo 12 para deixar um encontro gravado. O nome do projeto inclui o prefixo que os dois roteiros verificam. O banco e a caixa de e-mail ficam isolados nesse projeto.

```bash
COMPOSE_PROJECT_NAME="mymeetings-cap10-ensaio-cap11-cap12-cap13-$(./m hex 5)" || exit 1
export COMPOSE_PROJECT_NAME
export COMPOSE_FILE=compose.yaml
export MYMEETINGS_HTTP_PORT=0
export MYMEETINGS_MAIL_PORT=0
export MYMEETINGS_WORKER_MODE=all

docker compose up -d --build
./m lab scripts/check-meeting-schedule.py

query_db() {
  docker compose exec -T postgres sh -ec '
    exec psql -X -v ON_ERROR_STOP=1 -At -U "$POSTGRES_USER" -d "$POSTGRES_DB" "$@"
  ' psql "$@"
}

BANCO="$(docker compose ps -q postgres)"
ENCONTROS_ANTES="$(query_db -c 'SELECT id, group_id, organizer_id, starts_at, ends_at FROM meetings.meetings ORDER BY id;')"
HISTORICO_ANTES="$(query_db -c 'SELECT scriptname, applied FROM app.migrationsjournal ORDER BY scriptname;')"
(
  set -e
  trap 'echo "Confira o banco e o histórico de migrações." >&2' ERR
  test -n "$BANCO"
  test -n "$ENCONTROS_ANTES"
  test "$(printf '%s\n' "$HISTORICO_ANTES" | wc -l | tr -d '[:space:]')" = 6
)
```

Baixe o [anexo incremental do capítulo 13](arquivos/mymeetings-capitulo-13-inscricoes.tar.gz) ao lado de `MyMeetings.slnx`. Ele contém a migration `007_create_meeting_registrations.sql`, a política de inscrição, a entrada HTTP, a transação e os testes. O utilitário `scripts/meeting_registration_support.py` mantém o bloqueio de laboratório até que as duas requisições estejam esperando no PostgreSQL. O mesmo utilitário será usado para disputar a vaga com um cancelamento no capítulo 14. Aplique a etapa e observe que o encontro anterior ganha capacidade sem mudar seu ID ou seus horários.

```bash
./m tar -tzf mymeetings-capitulo-13-inscricoes.tar.gz
./m tar -xzf mymeetings-capitulo-13-inscricoes.tar.gz

docker compose stop api
docker compose up -d --build
HISTORICO_DEPOIS="$(query_db -c 'SELECT scriptname, applied FROM app.migrationsjournal ORDER BY scriptname;')"
(
  set -e
  trap 'echo "Confira o banco e o histórico de migrações." >&2' ERR
  test "$(docker compose ps -q postgres)" = "$BANCO"
  test "$(query_db -c 'SELECT id, group_id, organizer_id, starts_at, ends_at FROM meetings.meetings ORDER BY id;')" = "$ENCONTROS_ANTES"
  test "$(query_db -c 'SELECT count(*) FROM meetings.meetings WHERE capacity <> 20;')" = 0
  test "$(query_db -c 'SELECT count(*) FROM meetings.meeting_registrations;')" = 0
  test "$(printf '%s\n' "$HISTORICO_DEPOIS" | head -n 6)" = "$HISTORICO_ANTES"
  test "$(printf '%s\n' "$HISTORICO_DEPOIS" | wc -l | tr -d '[:space:]')" = 7
  printf '%s\n' "$HISTORICO_DEPOIS"
)
```

## Exercício 2 · Dispute a última vaga

O roteiro confirma duas contas pelo Mailpit, publica um grupo e organiza um encontro de uma vaga. A primeira vez que ler o código, procure a função `last_seat`. Uma sessão de teste trava a linha do encontro. Duas requisições HTTP, com sessões próprias, começam juntas. O roteiro consulta `pg_stat_activity` e só libera a linha ao encontrar as duas transações esperando pelo bloqueio. A aplicação usa seus componentes normais durante todo o ensaio.

```bash
./m lab scripts/check-meeting-registrations.py
query_db -c 'SELECT m.title, m.capacity, count(r.member_id) AS inscricoes FROM meetings.meetings AS m LEFT JOIN meetings.meeting_registrations AS r ON r.meeting_id = m.id GROUP BY m.id ORDER BY m.title;'
docker compose run --rm --no-deps migrator
(
  set -e
  trap 'echo "Confira o banco e o histórico de migrações." >&2' ERR
  test "$(query_db -c 'SELECT scriptname, applied FROM app.migrationsjournal ORDER BY scriptname;')" = "$HISTORICO_DEPOIS"
)
```

Qualquer uma das duas contas pode vencer. Espere um `201`, um `409` e exatamente uma inscrição no banco, vinculada à conta que recebeu `201`. A agenda deve mostrar zero vagas. O roteiro repete a chamada da pessoa inscrita e exige `200` com o mesmo registro, enquanto a outra continua recebendo `409`.

## Exercício 3 · Rode as regras em Release

Os testes de domínio cobrem a última vaga, a lotação, o limite exato do horário e o retry de uma inscrição existente. O exercício anterior cobre a concorrência real. Os dois níveis se complementam. Uma decisão correta com dados fixos precisa continuar correta quando duas transações leem e escrevem o mesmo encontro.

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

Espere 25 testes de domínio e três de infraestrutura. No [próximo capítulo](14%20-%20Cancele%20inscri%C3%A7%C3%B5es%20e%20promova%20a%20lista%20de%20espera.md), vamos usar o cancelamento para liberar uma vaga e modelar como ela passa à primeira pessoa na lista de espera.
