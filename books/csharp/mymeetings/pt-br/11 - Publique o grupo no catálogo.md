# 11. Publique o grupo no catálogo

A aprovação chegou. Rui encontrou dois grupos com o mesmo nome. Como provar qual deles nasceu do pedido de Lia?

## Mapa do capítulo

- Acompanhar a proposta aprovada até o grupo que os membros podem encontrar.
- Separar a identidade da proposta da identidade do grupo e preservar o vínculo entre as duas.
- Gravar o recibo, a mudança de estado e o grupo em uma transação de Meetings.
- Abrir a consulta do catálogo pela fachada e aplicar a migration às propostas aprovadas no capítulo anterior.
- Reentregar a mesma aprovação e conferir o mesmo grupo no PostgreSQL e na API.

## Da decisão de Administration ao catálogo de Meetings

No [capítulo 10](10%20-%20Cadastre%2C%20confirme%20e%20autentique%20uma%20conta.md), Lia pôde entrar com sua própria conta, enviar uma proposta e acompanhar seu estado até `Accepted`. Agora uma outra pessoa, que nunca participou da proposta, poderá encontrar o grupo ao entrar no MyMeetings.

![Quadro original da proposta de grupo. A aprovação parte da faixa de Administration e volta para Meetings, onde o fluxo segue para a criação do grupo.](imagens/proposta-de-grupo.jpg)

*Figura 1. Quadro de Event Storming da proposta de grupo. Kamil Grzybek, licença MIT.*

Siga a seta de volta para Meetings. Administration tomou uma decisão e publicou o evento de integração `MeetingGroupProposalAccepted`. Meetings recebe o fato, recupera a proposta pelos próprios dados e aplica a decisão. A resposta `204` da moderação confirma que Administration registrou o aceite. Entre essa resposta e o processamento pelo worker, ainda pode haver um intervalo em que o catálogo permanece igual. Essa é a consistência eventual entre os módulos. [Integração entre módulos no projeto original](https://github.com/kgrzybek/modular-monolith-with-ddd/blob/91c8ef24b4cb6ef558c95d8267fa07d68c7059f8/README.md#37-modules-integration)

## 1. Dê uma identidade ao grupo

A proposta guarda o pedido, seu autor e o andamento da aprovação. O grupo terá encontros e participantes, portanto precisa de uma identidade que possa referenciar ao longo desse ciclo. `MeetingGroup.FromApprovedProposal` exige uma proposta em `Accepted` e copia nome, descrição, localização e autor. A data de aprovação vem do evento. O ID de Lia fica registrado como `created_by`. O ID de quem aprovou continua na decisão auditada de Administration.

No projeto original, a construção do grupo usa o mesmo valor de UUID da proposta em um tipo próprio de `MeetingGroupId`. Nesta edição, usamos um UUID novo para o grupo e conservamos a origem explicitamente em `proposal_id`. O PostgreSQL aplica duas regras. A chave primária identifica o grupo. A restrição `UNIQUE` em `proposal_id` garante que uma mesma proposta só dê origem a um grupo, inclusive se outro caminho de escrita for introduzido. A chave estrangeira assegura que a proposta esteja no mesmo schema de Meetings. [Escrita e leitura de grupos no projeto original](https://github.com/kgrzybek/modular-monolith-with-ddd/blob/91c8ef24b4cb6ef558c95d8267fa07d68c7059f8/README.md#34-module-requests-processing-via-cqrs) · [Restrições no PostgreSQL 18](https://www.postgresql.org/docs/18/ddl-constraints.html)

## A ficha que liga o pedido ao grupo

Dobre uma folha em quatro. Anote o ID da proposta P, o ID do aviso de aprovação M, o ID do grupo G e o ID da conta de Lia. Na decisão, anote à parte quem aprovou. A pessoa que moderou não se tornou dona do grupo.

Por enquanto, desenhe o caminho no papel. Só depois de aplicar a migration `005` no exercício 1, siga M até `meetings.approval_inbox_messages`. Confira o valor de `proposal_id`. Use P para encontrar G em `meetings.meetinggroups` e procure o ID de Lia em `created_by`. Repita a entrega e refaça o caminho. G precisa ser o mesmo. Se apagar G e publicar outro grupo com o mesmo nome, a quantidade continuará igual e a ficha revelará a troca.

Guarde essa ficha para o capítulo 22. O teste de banco vai entregar duas vezes o mesmo objeto de aprovação e conferir a ligação entre a proposta e o recibo.

## 2. Faça a mudança inteira em um commit

Em `PostgresApprovalInbox.ApplyAsync`, `SELECT ... FOR UPDATE` trava a linha da proposta durante a aplicação. Se duas entregas da mesma proposta chegarem juntas, uma espera a outra terminar. Depois de carregar a proposta, o consumer tenta registrar o recibo na inbox. O `INSERT ... ON CONFLICT DO NOTHING` devolve zero linhas afetadas se já existir o `message_id` ou o `proposal_id`, pois a tabela tem uma restrição de unicidade para cada coluna. Esse retorno permite sair antes de chamar `Accept()` de novo. O domínio continua recusando uma segunda transição para `Accepted`, como nos testes do capítulo 5. [Bloqueios explícitos no PostgreSQL 18](https://www.postgresql.org/docs/18/explicit-locking.html) · [INSERT e ON CONFLICT no PostgreSQL 18](https://www.postgresql.org/docs/18/sql-insert.html)

Leia este trecho depois do registro do recibo e da gravação de `status_code`. A variável `transaction` é a mesma que os dois comandos anteriores receberam.

```csharp
var group = MeetingGroup.FromApprovedProposal(proposal, message.DecidedAt);
await InsertGroupAsync(connection, transaction, group, cancellationToken);
await transaction.CommitAsync(cancellationToken);
return true;
```

| Momento de uma falha | O que a próxima entrega encontra |
| --- | --- |
| Antes do commit em Meetings | O PostgreSQL desfaz as escritas da transação. A nova tentativa pode registrar o recibo, aplicar a aprovação e criar o grupo. |
| Depois do commit em Meetings e antes de confirmar a outbox de Administration | O grupo já está no catálogo e a inbox já tem o recibo. A nova tentativa encontra o recibo, devolve `false` e o worker pode confirmar a outbox. |

Repare no alcance da transação. Inbox, estado da proposta e grupo são dados de Meetings. A confirmação da outbox é uma operação posterior de Administration. Esse intervalo explica por que fazemos o teste interrompendo o worker depois do primeiro commit. Idempotência aqui significa que processar a entrega novamente preserva o efeito visível e a identidade do grupo.

## 3. Leia o catálogo pela fachada

Lia já recebeu o aceite e Rui ainda não vê o grupo. Que identificador cada um deve procurar? Na referência modernizada, a consulta de detalhe usa o próprio identificador da proposta. O roteiro `./m api` acompanha a passagem de `404` a `200` nesse endereço. Aqui, consulte a lista com uma sessão ativa e procure a ligação entre o grupo G e a proposta P no banco. Se guardar apenas P e procurar um grupo cujo `id` seja P, você pode anunciar uma falha mesmo depois da publicação.

`GET /api/meetings/meetingGroups` exige uma sessão e devolve `id`, `name`, `description`, `city` e `countryCode`. O controller chama `IMeetingsModule.GetMeetingGroupsAsync`. O leitor usa SQL no schema de Meetings e devolve `MeetingGroupDto`. Essa consulta serve a todos os membros autenticados. A consulta de propostas do capítulo anterior continua filtrando pelo autor da sessão. Uma rota responde “quais grupos posso encontrar?”. A outra responde “como andam as minhas propostas?”. O catálogo começa com uma lista ordenada por nome e ID. A ordenação torna o resultado previsível mesmo quando dois grupos têm o mesmo nome.

## Exercício 1 · Preserve a aprovação que já existia

Continue com os arquivos do capítulo 10, na pasta `mymeetings-livro`. Use Bash, Docker com Compose. Os comandos criam um banco descartável para este capítulo com portas locais escolhidas pelo Docker. A primeira execução reaproveita o roteiro do capítulo 10. O prefixo `mymeetings-cap10-ensaio-` é exigido por esse roteiro. Execute os blocos no mesmo terminal.

```bash
COMPOSE_PROJECT_NAME="mymeetings-cap10-ensaio-cap11-$(./m hex 5)" || exit 1
export COMPOSE_PROJECT_NAME
export COMPOSE_FILE=compose.yaml
export MYMEETINGS_HTTP_PORT=0
export MYMEETINGS_MAIL_PORT=0
export MYMEETINGS_WORKER_MODE=all

docker compose up -d --build
./m lab scripts/check-identity-release.py

query_db() {
  docker compose exec -T postgres sh -ec '
    exec psql -X -v ON_ERROR_STOP=1 -At -U "$POSTGRES_USER" -d "$POSTGRES_DB" "$@"
  ' psql "$@"
}

PROPOSTA_ANTIGA="$(query_db -c "SELECT id FROM meetings.meetinggroupproposals WHERE status_code = 'Accepted';")"
docker run --rm -i --network none python:3.13-slim python -c 'import sys; from uuid import UUID; UUID(sys.argv[1])' "$PROPOSTA_ANTIGA"
BANCO="$(docker compose ps -q postgres)"
HISTORICO_ANTERIOR="$(query_db -c 'SELECT scriptname, applied FROM app.migrationsjournal ORDER BY scriptname;')"
(
  set -e
  trap 'echo "Confira o banco e o histórico de migrações." >&2' ERR
  test "$(printf '%s\n' "$HISTORICO_ANTERIOR" | wc -l | tr -d '[:space:]')" = 4
)
```

Baixe o [anexo incremental do capítulo 11](arquivos/mymeetings-capitulo-11-catalogo.tar.gz) para a pasta de `MyMeetings.slnx`. A migration `005_create_meeting_groups.sql` cria a tabela e preenche o catálogo com as propostas que já estavam em `Accepted`. Ela usa a data do recibo em Meetings e conserva a autoria. Assim, quem seguiu os capítulos em ordem vê o mesmo resultado de quem aplica as cinco migrations em um banco novo e aprova uma proposta em seguida. Pare a API da etapa anterior antes da migration para pausar o worker durante o preenchimento do catálogo.

```bash
./m tar -tzf mymeetings-capitulo-11-catalogo.tar.gz
./m tar -xzf mymeetings-capitulo-11-catalogo.tar.gz

docker compose stop api
docker compose up -d --build
HISTORICO_ATUAL="$(query_db -c 'SELECT scriptname, applied FROM app.migrationsjournal ORDER BY scriptname;')"
GRUPO_ANTIGO="$(query_db -c "
  SELECT g.id FROM meetings.meetinggroups AS g
  JOIN meetings.meetinggroupproposals AS p ON p.id = g.proposal_id
  JOIN meetings.approval_inbox_messages AS i ON i.proposal_id = p.id
  WHERE p.id = '$PROPOSTA_ANTIGA'::uuid AND p.status_code = 'Accepted'
    AND g.created_by = p.proposed_by AND g.approved_at = i.decided_at;")"
(
  set -e
  trap 'echo "Confira o banco e o histórico de migrações." >&2' ERR
  test "$(docker compose ps -q postgres)" = "$BANCO"
  test "$(printf '%s\n' "$HISTORICO_ATUAL" | head -n 4)" = "$HISTORICO_ANTERIOR"
  test "$(printf '%s\n' "$HISTORICO_ATUAL" | wc -l | tr -d '[:space:]')" = 5
  docker run --rm -i --network none python:3.13-slim python -c 'import sys; from uuid import UUID; UUID(sys.argv[1])' "$GRUPO_ANTIGO"
  printf 'Proposta anterior %s → grupo %s\n' "$PROPOSTA_ANTIGA" "$GRUPO_ANTIGO"
)
```

## Exercício 2 · Entregue a mesma aprovação duas vezes

O roteiro usa três contas descartáveis. Uma pessoa propõe, outra modera, e a terceira lista o catálogo. Primeiro, enquanto a proposta está na pauta, a terceira pessoa vê o mesmo catálogo que via antes. O worker roda no modo de teste `before-approval-ack`. Ao aplicar a aprovação, grava as três mudanças em Meetings e interrompe o processamento antes de confirmar a outbox de Administration. Você consegue observar o grupo no catálogo nesse momento.

O roteiro recria apenas a API com o worker em modo `all`. Como `published_at` ainda está vazio, o worker lê de novo a mesma linha da outbox. O teste acompanha o mesmo `message_id` nos logs em Release, com `True` na primeira aplicação e `False` na segunda. Depois confere `published_at`, um único recibo e o ID do grupo original, tanto no banco quanto na resposta do catálogo.

```bash
./m lab scripts/check-meeting-group-catalog.py

docker compose run --rm --no-deps migrator
(
  set -e
  trap 'echo "Confira o banco e o histórico de migrações." >&2' ERR
  test "$(query_db -c 'SELECT scriptname, applied FROM app.migrationsjournal ORDER BY scriptname;')" = "$HISTORICO_ATUAL"
  test "$(query_db -c "SELECT id FROM meetings.meetinggroups WHERE proposal_id = '$PROPOSTA_ANTIGA'::uuid;")" = "$GRUPO_ANTIGO"
)
```

Os logs do ensaio mostram uma mensagem aplicada e depois aquela mesma mensagem confirmada sem alteração no catálogo. Compare isso com clicar duas vezes em aprovar. No capítulo 9 vimos que Administration aceita a decisão uma vez. Aqui a decisão já foi aceita e é o transporte que repete a entrega a Meetings.

## Exercício 3 · Rode os testes do domínio e da infraestrutura

Os novos testes do domínio exercitam a criação a partir de uma proposta aprovada e a recusa quando ela ainda está em avaliação. Os três testes de infraestrutura montam o decorator de unidade de trabalho com um handler de teste. Confira quando ele confirma a gravação. Para examinar o registro no Autofac e a ordem dos outros decorators, volte à composição do capítulo 7. O fluxo HTTP exercita a cadeia montada. Use o SDK no Docker para executar as duas suítes em Release.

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

Espere 12 testes de domínio e três de infraestrutura. No [próximo capítulo](12%20-%20Organize%20o%20primeiro%20encontro%20do%20grupo.md), vamos modelar o primeiro encontro do grupo e as permissões de quem pode organizá-lo.
