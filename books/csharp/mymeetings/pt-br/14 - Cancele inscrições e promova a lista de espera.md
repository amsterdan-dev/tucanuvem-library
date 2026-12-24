# 14. Cancele inscrições e promova a lista de espera

O encontro tem uma vaga. Lia está inscrita. Rui é o primeiro da fila e Bia é a segunda. Lia cancela. A ligação cai antes que a página mostre a resposta. Ela abre o site e repete o cancelamento. A fila andou duas vezes?

## Mapa do capítulo

- Separar a inscrição confirmada da entrada na lista de espera.
- Definir a ordem da fila e a resposta que cada conta pode consultar.
- Reutilizar o bloqueio do encontro para cancelar e promover a primeira pessoa em uma transação.
- Verificar no Docker que dois cancelamentos da mesma inscrição promovem uma única pessoa, mesmo com uma nova tentativa concorrente de inscrição.
- Aplicar a migration sem mudar as inscrições confirmadas do capítulo anterior.

## Quem fica com a vaga de Lia?

No [capítulo 13](13%20-%20Abra%20as%20inscri%C3%A7%C3%B5es%20e%20proteja%20a%20%C3%BAltima%20vaga.md), duas pessoas disputaram uma vaga. Uma se inscreveu e a outra recebeu `409`. Agora quem encontra o encontro lotado pode entrar numa fila. Quando Lia cancela a inscrição antes do início, a primeira pessoa dessa fila passa a ocupar a vaga. Se ninguém estiver esperando, a próxima inscrição pode ocupar o lugar.

![Quadro original de Event Storming sobre organização do encontro e participação.](imagens/organizacao-do-encontro.jpg)

*Figura 1. Quadro de Event Storming do encontro. Kamil Grzybek, licença MIT.*

No projeto do autor, `AddNotAttendee` registra a decisão de não comparecer e procura uma entrada ativa da lista de espera por ordem de inscrição. A entrada promovida muda de estado, e a pessoa passa a ser participante do encontro. Neste laboratório, o cancelamento remove a inscrição vigente. A promoção remove a entrada de espera e cria uma inscrição confirmada. Os registros das duas tabelas representam o estado atual da participação. [Comportamento no agregado original](https://github.com/kgrzybek/modular-monolith-with-ddd/blob/91c8ef24b4cb6ef558c95d8267fa07d68c7059f8/src/Modules/Meetings/Domain/Meetings/Meeting.cs)

## 1. Modele a fila como um estado próprio

Antes de simular uma desistência, anote o que representa a linha da sua consulta. A agenda deste livro mostra os encontros do grupo. Mesmo depois que Lia desiste, o encontro continua na agenda e outra pessoa pode ocupar a vaga. Na referência modernizada, a agenda pessoal mostra presenças ativas. Ao confirmar, desistir e confirmar de novo, a pessoa deve ver uma ocorrência, depois nenhuma e por fim uma só. A reunião continua existindo nos três momentos.

O papel de anfitrião também muda a previsão. Na referência, se Lia é a única anfitriã, a tentativa de sair deve falhar e a fila fica como estava. Se duas pessoas tentam renunciar ao mesmo tempo, a segunda decisão precisa levar a primeira em conta. Qual é o ponto comum com a última vaga do capítulo 13? Nos dois casos a decisão depende de um conjunto de pessoas e a reunião fornece a linha que os dois pedidos podem bloquear.

`meeting_registrations` guarda quem tem uma vaga. `meeting_waitlist` guarda quem está esperando. Entrar na espera é um pedido explícito depois que a inscrição direta falha por lotação. `MeetingWaitlistRules` aceita uma nova entrada se o encontro estiver lotado e ainda não tiver começado. Uma conta inscrita recebe `409` ao pedir lugar na fila. Uma conta que já está esperando recebe `200` e conserva a entrada original.

A migration adiciona uma chave primária `(meeting_id, member_id)` para controlar a identidade da entrada. Para a ordem, o PostgreSQL atribui um `queue_order` crescente quando faz o `INSERT`. O adaptador insere com a linha do encontro bloqueada. A ordem reflete a admissão à fila no banco. Dois cliques simultâneos podem chegar quase juntos e a ordem depende de qual transação obtém o bloqueio primeiro. `joined_at` serve para exibir o instante de entrada. A posição exibida conta quantas entradas do encontro têm uma ordem menor ou igual à da conta. Pode haver intervalos nos números gerados pela sequência. O `COUNT` faz a próxima pessoa aparecer na posição 1 mesmo depois de remover a primeira. [Colunas de identidade no PostgreSQL 18](https://www.postgresql.org/docs/18/ddl-identity-columns.html) · [Ordenação e `LIMIT` no PostgreSQL 18](https://www.postgresql.org/docs/18/sql-select.html#SQL-ORDERBY)

| Operação | O que a conta recebe |
| --- | --- |
| `PUT .../waitlist/me` | `200` ao repetir uma entrada existente, mesmo no instante de início. Para uma nova entrada, `201` ao entrar ou `409` quando há vaga, a conta já está inscrita ou o prazo acabou |
| `GET .../participation/me` | `200` com `registered`, `waiting` ou `none`. Em `waiting`, inclui a posição atual. |
| `DELETE .../registrations/me` | `204` quando cancela a própria inscrição ou quando a conta já está sem inscrição. Uma inscrição existente em um encontro que já começou recebe `409`. |

Nas rotas da tabela, `...` corresponde ao prefixo `/api/meetings/meetingGroups/{groupId}/meetings/{meetingId}`. A API verifica se o encontro pertence ao grupo indicado. O servidor lê a identidade da sessão para escolher a conta. As escritas continuam exigindo antiforgery. A consulta de participação mostra apenas o estado da própria conta. A lista de espera continua separada da inscrição confirmada. Chamar `DELETE .../registrations/me` enquanto aguarda mantém a pessoa na fila.

## Anote as pessoas antes de contar as vagas

Quem passa a ocupar a vaga depois de cada pedido? Cubra as três últimas colunas e complete de memória. Considere que ainda falta uma hora para o encontro.

| Pedido de cancelamento | Inscrição | Primeiro lugar | Segundo lugar |
| --- | --- | --- | --- |
| Uma pessoa sem inscrição tenta cancelar | Lia | Rui | Bia |
| Lia cancela | Rui | Bia | Vazio |
| Lia repete | Rui | Bia | Vazio |

Os três pedidos podem devolver `204`. A resposta só diz que a conta que fez o pedido ficou sem aquela inscrição. Para confirmar a promoção, consulte a participação de Rui e a posição de Bia. Trocar os dois preservaria as contagens e quebraria a ordem da fila.

Agora mande os dois pedidos de Lia quase juntos. A primeira transação que encontra a inscrição libera uma vaga e promove Rui. A segunda, ao conseguir consultar a mesma linha do encontro, já encontra Lia fora. Nenhuma outra vaga foi liberada. No capítulo 22 você vai aprender a segurar essa linha até as duas tentativas estarem esperando.

![Se Lia ainda ocupa a vaga, Rui entra e Bia passa à primeira posição. Se Lia já saiu, o cancelamento mantém a fila. Os dois caminhos terminam com 204.](imagens/percurso-14.png)

*Encontros · Tucanuvem. Anote as pessoas antes de contar as vagas*

## 2. Cancele e promova no mesmo commit

Desde o capítulo 13, o `PUT` da inscrição direta usa `SELECT ... FOR UPDATE` para arbitrar uma vaga. O pedido de entrar na fila e o cancelamento usam a mesma linha. Essa coordenação faz com que uma nova inscrição aguarde até o PostgreSQL confirmar o cancelamento e a promoção. Ela então conta as inscrições novamente. Se a fila já recebeu a vaga, o encontro continua lotado. [Bloqueios de linha no PostgreSQL 18](https://www.postgresql.org/docs/18/explicit-locking.html#LOCKING-ROWS) · [Isolamento `ReadCommitted` no PostgreSQL 18](https://www.postgresql.org/docs/18/transaction-iso.html#XACT-READ-COMMITTED)

Em `CancelAsync`, o adaptador carrega a inscrição da conta dentro da transação. Se ela já não existe, o cancelamento devolve `204` sem mudar a fila. Quando a inscrição existe e o encontro ainda pode ser alterado, o adaptador remove a inscrição da conta. Em seguida `PromoteFirstAsync` escolhe a cabeceira da fila.

```sql
WITH first_in_line AS (
    SELECT member_id
    FROM meetings.meeting_waitlist
    WHERE meeting_id = @meeting_id
    ORDER BY queue_order
    LIMIT 1
), promoted AS (
    DELETE FROM meetings.meeting_waitlist AS waiting
    USING first_in_line AS first
    WHERE waiting.meeting_id = @meeting_id AND waiting.member_id = first.member_id
    RETURNING waiting.member_id
)
INSERT INTO meetings.meeting_registrations (meeting_id, member_id, registered_at)
SELECT @meeting_id, member_id, @registered_at FROM promoted
```

O `RETURNING` fornece à nova inscrição o ID efetivamente removido da fila. Se a fila está vazia, `promoted` não fornece linhas e a vaga continua livre. A data da promoção é a data da nova inscrição confirmada. A posição anterior era baseada no momento de entrada na lista de espera. [Comandos de escrita em expressões `WITH` no PostgreSQL 18](https://www.postgresql.org/docs/18/queries-with.html#QUERIES-WITH-MODIFYING)

| Se acontecer | O que a próxima operação vê |
| --- | --- |
| A transação falha antes do commit | A inscrição original e a fila permanecem como estavam. |
| A transação confirma e a resposta do cancelamento se perde | O retry da mesma conta, enquanto ela estiver sem inscrição, recebe `204` e deixa a promoção intacta. |
| Uma inscrição direta concorrente espera o cancelamento | Ela verifica a capacidade após o commit. Só há vaga se o cancelamento não promoveu ninguém e houver lugar livre. |

A consistência vale para as três escritas, incluindo a remoção da inscrição de Lia. Como todas pertencem a Meetings, um commit resolve o fluxo. Se o INSERT da pessoa promovida falhar, o PostgreSQL também desfaz a remoção da fila e restaura a inscrição de Lia. A confirmação pode ser observada pela consulta `participation/me`. A API devolve `204` ao cancelamento, sem passar o ID da outra pessoa na resposta.

## Exercício 1 · Preserve inscrições confirmadas

Continue na pasta `mymeetings-livro` com o estado dos arquivos do capítulo 13. Use Bash, Docker com Compose no mesmo terminal. O nome do projeto contém os prefixos esperados pelos roteiros da trilha. Ele cria um banco descartável e deixa o Docker escolher as portas locais. O roteiro anterior deixa uma inscrição confirmada para a migration preservar.

```bash
COMPOSE_PROJECT_NAME="mymeetings-cap10-ensaio-cap11-cap12-cap13-cap14-$(./m hex 5)" || exit 1
export COMPOSE_PROJECT_NAME
export COMPOSE_FILE=compose.yaml
export MYMEETINGS_HTTP_PORT=0
export MYMEETINGS_MAIL_PORT=0
export MYMEETINGS_WORKER_MODE=all

docker compose up -d --build
./m lab scripts/check-meeting-registrations.py

query_db() {
  docker compose exec -T postgres sh -ec '
    exec psql -X -v ON_ERROR_STOP=1 -At -U "$POSTGRES_USER" -d "$POSTGRES_DB" "$@"
  ' psql "$@"
}

BANCO="$(docker compose ps -q postgres)"
INSCRICOES_ANTES="$(query_db -c 'SELECT meeting_id, member_id, registered_at FROM meetings.meeting_registrations ORDER BY meeting_id, member_id;')"
HISTORICO_ANTES="$(query_db -c 'SELECT scriptname, applied FROM app.migrationsjournal ORDER BY scriptname;')"
(
  set -e
  trap 'echo "Confira o banco e o histórico de migrações." >&2' ERR
  test -n "$BANCO"
  test -n "$INSCRICOES_ANTES"
  test "$(printf '%s\n' "$HISTORICO_ANTES" | wc -l | tr -d '[:space:]')" = 7
)
```

Baixe o [anexo incremental do capítulo 14](arquivos/mymeetings-capitulo-14-lista-de-espera.tar.gz) ao lado de `MyMeetings.slnx`. O anexo acrescenta a migration `008_create_meeting_waitlist.sql`, as regras de entrada e cancelamento, a consulta e a promoção no adaptador PostgreSQL. Aplique a etapa no mesmo banco. A lista de espera começa vazia.

```bash
./m tar -tzf mymeetings-capitulo-14-lista-de-espera.tar.gz
./m tar -xzf mymeetings-capitulo-14-lista-de-espera.tar.gz

docker compose stop api
docker compose up -d --build
HISTORICO_DEPOIS="$(query_db -c 'SELECT scriptname, applied FROM app.migrationsjournal ORDER BY scriptname;')"
(
  set -e
  trap 'echo "Confira o banco e o histórico de migrações." >&2' ERR
  test "$(docker compose ps -q postgres)" = "$BANCO"
  test "$(query_db -c 'SELECT meeting_id, member_id, registered_at FROM meetings.meeting_registrations ORDER BY meeting_id, member_id;')" = "$INSCRICOES_ANTES"
  test "$(query_db -c 'SELECT count(*) FROM meetings.meeting_waitlist;')" = 0
  test "$(printf '%s\n' "$HISTORICO_DEPOIS" | head -n 7)" = "$HISTORICO_ANTES"
  test "$(printf '%s\n' "$HISTORICO_DEPOIS" | wc -l | tr -d '[:space:]')" = 8
  printf '%s\n' "$HISTORICO_DEPOIS"
)
```

## Exercício 2 · Faça a vaga passar para a pessoa certa

O roteiro organiza um encontro de uma vaga e inscreve a organizadora. Duas pessoas entram na lista. A primeira repete o pedido para confirmar que continua na posição 1. O script envia o DELETE de inscrição tanto de uma conta de fora quanto de uma conta que está na fila. Ambos recebem `204`, e a vaga e as posições continuam iguais. Depois instala uma restrição temporária no banco descartável para impedir o INSERT da primeira pessoa da fila. Ao cancelar a inscrição, a API devolve `500` e o teste confere que a vaga continua ocupada e a fila continua na mesma ordem. O roteiro remove a restrição antes de prosseguir.

Na disputa final, o ensaio segura a linha do encontro até o PostgreSQL mostrar três transações esperando. São dois cancelamentos enviados em sessões da mesma conta e uma tentativa de inscrição direta por alguém de fora da fila.

```bash
./m lab scripts/check-meeting-waitlist.py
docker compose run --rm --no-deps migrator
(
  set -e
  trap 'echo "Confira o banco e o histórico de migrações." >&2' ERR
  test "$(query_db -c 'SELECT scriptname, applied FROM app.migrationsjournal ORDER BY scriptname;')" = "$HISTORICO_DEPOIS"
)
```

Os dois cancelamentos recebem `204`, e a inscrição concorrente recebe `409`. A consulta individual e o banco devem mostrar a primeira pessoa como inscrita e a segunda na posição 1. Depois a primeira cancela e a segunda passa para inscrita. Quando a segunda cancela, a fila já está vazia. A vaga então volta a aparecer na agenda e pode ser ocupada por inscrição direta.

## Exercício 3 · Verifique prazo e repetição no domínio

Os testes unitários usam um instante fixo para conferir a regra no segundo exato em que o encontro começa. Eles verificam as decisões da lista de espera e do cancelamento. O exercício em Docker verifica a ordem e a atomicidade observadas pelas contas e pelo PostgreSQL.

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

Espere 33 testes de domínio e três de infraestrutura. No [próximo capítulo](15%20-%20Da%20cobran%C3%A7a%20%C3%A0%20assinatura%20ativa.md), vamos entrar no módulo Payments e modelar o ciclo de uma assinatura, começando pela diferença entre cobrar, confirmar um pagamento e habilitar o grupo.
