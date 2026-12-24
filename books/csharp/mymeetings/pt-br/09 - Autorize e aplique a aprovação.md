# 9. Autorize e aplique a aprovação

Lia pediu a Rui que verificasse a proposta. Rui é membro do site. Bia e Caio trabalham na moderação e clicam em aprovar quase ao mesmo tempo. Os três tentaram a mesma ação. O que muda para cada pessoa?

## Mapa do capítulo

- Distinguir autenticação, permissão para moderar e a regra de decisão única.
- Proteger a pauta e a aprovação com uma política do ASP.NET Core.
- Gravar a decisão auditada e a outbox em uma transação de Administration.
- Aplicar a aprovação em Meetings e deduplicar a reentrega.
- Testar autorização, rollback e decisões concorrentes em Release no Docker.

## Quem pode decidir sobre a proposta?

A proposta de Lia já está na pauta. No [capítulo 8](08%20-%20Leve%20a%20proposta%20de%20Meetings%20at%C3%A9%20Administration.md), Administration recebeu a notícia e abriu a avaliação em `ToVerify`. Agora uma pessoa moderadora pode aprová-la. A API precisa primeiro reconhecer quem está chamando. Depois precisa conferir a permissão dessa pessoa. Por fim, o módulo precisa garantir que a avaliação ainda aceita uma decisão.

| Pergunta | Onde verificamos |
| --- | --- |
| Quem chamou a API? | A autenticação valida a credencial e extrai o ID da identidade. |
| Essa pessoa pode aprovar? | A política exige a permissão `meetings.proposals.approve`. |
| A proposta ainda pode ser decidida? | Administration só muda uma avaliação que está em `ToVerify`. |

Kamil Grzybek verifica permissões de ação na entrada HTTP. Seguimos a mesma ideia com uma política de autorização do ASP.NET Core. Ela protege o GET da pauta e o PATCH de aprovação. Para estudar a política antes de criar contas, este capítulo fornece credenciais descartáveis de laboratório. O Compose padrão sobe sem a chave que permite aceitar essas credenciais. O cadastro e a sessão com ASP.NET Core Identity entram na próxima etapa. [Segurança no MyMeetings original](https://github.com/kgrzybek/modular-monolith-with-ddd/blob/91c8ef24b4cb6ef558c95d8267fa07d68c7059f8/README.md#39-security) · [Autorização por políticas no ASP.NET Core](https://learn.microsoft.com/en-us/aspnet/core/security/authorization/policies?view=aspnetcore-10.0)

## 1. Aplique a migration sobre a solução do capítulo 8

Continue na pasta `mymeetings-livro`. Em Bash, inicie outro projeto Compose para o ensaio. Isso cria um volume dedicado à autorização e às falhas que vamos provocar. Os comandos usam Docker com Compose.

```bash
COMPOSE_PROJECT_NAME="mymeetings-cap09-ensaio-$(./m hex 5)" || exit 1
export COMPOSE_PROJECT_NAME
export COMPOSE_FILE=compose.yaml
export MYMEETINGS_HTTP_PORT=0

docker compose up -d --build

query_db() {
  docker compose exec -T postgres sh -ec '
    exec psql -X -v ON_ERROR_STOP=1 -At -U "$POSTGRES_USER" -d "$POSTGRES_DB" "$@"
  ' psql "$@"
}

ANTES="$(query_db -c 'SELECT scriptname, applied FROM app.migrationsjournal ORDER BY scriptname;')"
(
  set -e
  trap 'echo "Confira o banco e o histórico de migrações." >&2' ERR
  test "$(printf '%s\n' "$ANTES" | wc -l | tr -d '[:space:]')" = 2
  printf '%s\n' "$ANTES"
)
```

Se a comparação falhar, pare e confira se está usando o projeto Compose deste exercício. Os parênteses limitam a interrupção à conferência. Nos próximos capítulos mantenha o mesmo terminal até terminar cada ensaio. Antes de encerrar, anote o nome com `echo "$COMPOSE_PROJECT_NAME"`. Cada novo sufixo separa os volumes. `docker compose down` preserva o banco se você quiser retomá-lo com o nome anotado.

Baixe o [anexo incremental do capítulo 9](arquivos/mymeetings-capitulo-09-postgresql.tar.gz). Salve-o ao lado de `MyMeetings.slnx` e extraia na mesma pasta.

```bash
./m tar -tzf mymeetings-capitulo-09-postgresql.tar.gz
./m tar -xzf mymeetings-capitulo-09-postgresql.tar.gz

docker compose up -d --build

DEPOIS="$(query_db -c 'SELECT scriptname, applied FROM app.migrationsjournal ORDER BY scriptname;')"
(
  set -e
  trap 'echo "Confira o banco e o histórico de migrações." >&2' ERR
  test "$(printf '%s\n' "$DEPOIS" | head -n 2)" = "$ANTES"
  test "$(printf '%s\n' "$DEPOIS" | wc -l | tr -d '[:space:]')" = 3
  printf '%s\n' "$DEPOIS"
)
```

O DbUp aplica `003_approve_proposals.sql`. A migration acrescenta o código da decisão, o autor e o horário à tabela de moderação. Também cria a outbox de aprovação em Administration e a inbox correspondente em Meetings. O histórico das duas primeiras migrations continua com as datas originais.

## 2. Proteja a entrada administrativa

Abra `ApprovalAuthorization.cs` e o controller de Administration, em `src/MyMeetings.Api/Modules/Administration/`. A política exige uma identidade autenticada com o *claim* de permissão. Um *claim* é um atributo que o servidor usa para avaliar quem está chamando e quais ações estão liberadas. No exercício, essa informação vem de um token assinado com uma chave descartável. O servidor confere a assinatura, quem emitiu o token, a audiência, o prazo de validade e o identificador da pessoa. [Configuração de JWT bearer no ASP.NET Core](https://learn.microsoft.com/aspnet/core/security/authentication/configure-jwt-bearer-authentication?view=aspnetcore-10.0)

```csharp
services.AddAuthorizationBuilder().AddPolicy(Policy, policy =>
    policy.RequireAuthenticatedUser().RequireClaim(ClaimType, Permission));
```

O atributo `[Authorize(Policy = ApprovalAuthorization.Policy)]` aplica a regra aos dois endpoints do controller. Sem uma credencial válida, a API responde `401`. Um membro autenticado sem a permissão recebe `403`. Ao passar pela política, o controller usa o ID da identidade para preencher `decided_by`. O cliente envia apenas o ID da proposta na rota `PATCH /api/administration/meetingGroupProposals/{proposalId}/accept`.

O arquivo `compose.approval-test.yaml` monta somente a chave pública. O roteiro gera os tokens em um contêiner do laboratório com acesso à chave privada. A pasta `.lab-auth` fica fora do Git e do build do Docker. Quando a aplicação sobe apenas com `compose.yaml`, o mesmo token de laboratório recebe `401`, pois a API não tem a chave para verificar a assinatura. O laboratório testa a autorização sem antecipar a implementação de login.

## Quem pode decidir e quem decidiu primeiro

Desenhe três linhas com o mesmo número de proposta. Dê uma identidade válida a cada pessoa. Na de Rui, pare antes da consulta que muda o estado. Falta a permissão e a resposta é `403`.

Nas outras duas linhas marque a entrada na operação de decisão. Se Bia vencer, espere `204` para ela. Caio tinha autorização, mas quando chega sua vez a proposta já foi decidida. Ele recebe `409`. Trocar Bia por Caio não muda a regra. A evidência precisa conter uma decisão e o autor vencedor.

Agora retire os cliques da história e repita só a entrega do aviso vencedor. O programa deve reconhecer o recibo e continuar. Se você esperou outro `409`, volte à pergunta feita por cada operação. Uma tenta mudar uma proposta já decidida. A outra só precisa garantir que a notícia chegou.

## 3. Faça a decisão vencer uma única vez

Abra `PostgresProposalApprovals.cs` em `Administration.Infrastructure`. O SQL que grava a decisão também verifica o estado de origem.

```sql
UPDATE administration.meetinggroupproposals
SET status_code = 'Verified', decision_code = 'Accept',
    decided_by = @actor_id, decided_at = @decided_at
WHERE id = @id AND status_code = 'ToVerify'
```

Se duas pessoas autorizadas tentarem aprovar ao mesmo tempo, uma atualização adquire o lock da linha. No nível de isolamento `Read Committed`, a outra espera e o PostgreSQL reavalia o `WHERE` depois que a primeira conclui. Se o primeiro commit mudar a situação para `Verified`, a segunda alteração afeta zero linhas. Se a primeira transação for revertida, a proposta ainda pode estar em `ToVerify` e a outra tentativa pode prosseguir. [Isolamento de transações no PostgreSQL](https://www.postgresql.org/docs/18/transaction-iso.html#XACT-READ-COMMITTED)

Quando zero linhas mudam, o código consulta se o ID existe. Uma proposta ausente recebe `404`. Uma proposta já decidida recebe `409`. Quando uma linha muda, a transação inclui a mensagem `MeetingGroupProposalAccepted` na outbox de Administration. Só depois do commit o PATCH devolve `204`. Se o INSERT da mensagem falhar, o PostgreSQL também reverte a mudança de estado e a gravação dos dados de auditoria.

## 4. Aplique a decisão dentro de Meetings

![Outbox e inbox do MyMeetings. Na volta, a outbox de Administration entrega a decisão à inbox de Meetings.](imagens/outbox-inbox.jpg)

*Figura 1. Caminho da decisão de Administration para Meetings. Kamil Grzybek, licença MIT.*

No [quadro da proposta do capítulo 2](02%20-%20Modele%20a%20proposta%20com%20Event%20Storming.md), a faixa inferior decide, e a seta volta para Meetings. Abra `PostgresApprovalInbox.cs`. Meetings lê sua própria proposta com `FOR UPDATE` e reconstrói o agregado com o ID e o estado gravados. O método `Restore` reaproveita esses dados para carregar o objeto existente. Em seguida, o consumidor tenta registrar o ID da mensagem. Já havendo um registro com o mesmo ID, pode confirmar a entrega sem aplicar `Accept()` novamente.

Na primeira aplicação, o registro da inbox e a mudança para `Accepted` fazem parte da mesma transação de Meetings. Se aplicar a aprovação falhar, o registro da inbox também será revertido. Quando o worker vê que Meetings já aplicou a mensagem, preenche a marca de publicação da outbox de Administration. Se a API parar antes dessa última atualização, o mesmo evento volta e o ID da inbox protege o efeito. O capítulo termina com a proposta em `Accepted`. A criação e publicação do grupo no catálogo são operações posteriores em Meetings.

### Uma mensagem errada impede a volta?

Imagine que a aprovação de Lia já aguarde o caminho de volta. Na fila de ida, a proposta seguinte tem um número no envelope e outro no conteúdo. Se uma única captura envolver toda a rodada, o leitor para sempre na mesma entrada antes de chegar à aprovação. A cada meio segundo Lia espera outra vez.

Siga `RunOnceAsync`. Receber propostas, abrir a próxima avaliação e transportar decisões têm capturas separadas. A entrada inválida fica pendente. A aprovação já decidida ainda pode voltar. Também há falhas no caminho de volta. Imagine duas aprovações já lidas no mesmo lote. Para a primeira ainda falta a proposta em Meetings. Ela fica pendente com o identificador no aviso `approval_pending`. O laço prossegue e a segunda pode ser aplicada. Esse tratamento vale para a falha de operação durante a aplicação individual. Se a própria leitura do lote falhar, ainda não temos uma lista para percorrer. Se os primeiros dezesseis lugares continuarem ocupados por decisões impossíveis de aplicar, as próximas ainda podem ficar esperando. Acompanhe a idade das mensagens e trate as causas da espera.

O cancelamento do serviço interrompe a rodada e os modos de parada da bancada continuam respeitando o ponto escolhido. O problema da fila de ida permanece. Antes de pular uma proposta, defina que evidência guardar, quem pode corrigir o conteúdo e se a ordem precisa ser preservada.

## Exercícios

### Exercício 1 · Teste a autorização e a retomada

Na raiz da solução, prepare o par de chaves do ensaio. A API continua usando a imagem publicada em **Release**. `Release` é a configuração do build. `Production` é a configuração do ambiente do processo. O roteiro confere o ambiente que está rodando, e seus logs e respostas demonstram que a política está ativa nessa execução.

```bash
(
  set -e
  umask 077
  mkdir -p .lab-auth
  docker run --rm -i --network none --user "$(id -u):$(id -g)" -v "$PWD/.lab-auth:/work/.lab-auth" -w /work \
    mcr.microsoft.com/dotnet/sdk:10.0.405 bash -se <<'KEYS'
  umask 077
  if [ ! -f .lab-auth/private.pem ]; then
    openssl genpkey -algorithm RSA -pkeyopt rsa_keygen_bits:2048 -out .lab-auth/private.pem
  fi
  openssl pkey -in .lab-auth/private.pem -pubout -out .lab-auth/public.pem
  chmod 0644 .lab-auth/public.pem
KEYS
) || exit 1
export COMPOSE_FILE=compose.yaml:compose.approval-test.yaml
./m lab scripts/check-approval-release.py
```

| Cenário | Resultado observado |
| --- | --- |
| Sem credencial, com token vencido ou com o Compose sem a chave pública | `401` |
| Membro autenticado sem a permissão | `403`, sem registrar decisão |
| ID de proposta inexistente com permissão válida | `404` |
| Falha forçada na outbox de aprovação | `500`, e a proposta permanece em `ToVerify` sem auditoria de decisão |
| Aprovação feita | `204`, com autor e horário da decisão guardados |
| Aprovação repetida ou tentativa concorrente que perdeu | `409`, com uma única mensagem aplicada |

O script usa o modo `before-approval-ack` para parar o worker depois de aplicar `Accept()` em Meetings. Ele recria a API em modo normal. A entrega repete o mesmo ID e o teste confere que a data do primeiro processamento na inbox foi preservada. No ensaio concorrente, uma terceira conexão trava a linha da proposta. Duas sessões autorizadas enviam o PATCH com credenciais distintas. O script consulta `pg_stat_activity` e só libera a linha depois de observar os dois `UPDATE` esperando. Uma resposta precisa ser `204` e a outra, `409`. O banco deve guardar o autor que recebeu `204`, e a outbox e a inbox devem ter uma única mensagem cada para a proposta.

### Exercício 2 · Reaplique o migrador e rode os testes anteriores

```bash
docker compose run --rm --no-deps migrator
(
  set -e
  trap 'echo "Confira o banco e o histórico de migrações." >&2' ERR
  test "$(query_db -c 'SELECT scriptname, applied FROM app.migrationsjournal ORDER BY scriptname;')" = "$DEPOIS"
)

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

O histórico continua com três migrations. Os dez testes de domínio e os três de infraestrutura dos capítulos anteriores devem passar. O teste do domínio verifica a recusa da segunda chamada a `Accept()`. O teste do Docker verifica uma garantia complementar, a de que dois requests concorrentes e uma entrega repetida acabam com uma única decisão aplicada.

Ao terminar, execute `docker compose down` no terminal do ensaio e depois `unset COMPOSE_FILE`. Guarde o projeto para o [capítulo de cadastro, sessão e permissões com ASP.NET Core Identity](10%20-%20Cadastre%2C%20confirme%20e%20autentique%20uma%20conta.md).
