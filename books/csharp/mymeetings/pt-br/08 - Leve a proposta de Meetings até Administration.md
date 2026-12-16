# 8. Leve a proposta de Meetings até Administration

## Mapa do capítulo

- Trocar o armazenamento em memória por PostgreSQL 18 e aplicar a migration com DbUp.
- Gravar a proposta e a mensagem de outbox na mesma transação de Meetings.
- Entregar a mensagem à inbox de Administration e abrir a avaliação em outra transação.
- Verificar rollback, reentrega e retomada no Docker em Release.

## O POST respondeu. A proposta já chegou à moderação?

Lia enviou a proposta do grupo de arquitetura e recebeu um ID. No [capítulo 7](07%20-%20Atravesse%20o%20pipeline%20do%20comando.md), esse recibo saía depois que a Unit of Work confirmava a escrita em memória. Agora o recibo significa que o PostgreSQL confirmou a proposta e o registro necessário para entregar a notícia a Administration. A pessoa moderadora poderá vê-la depois que a inbox for processada.

Imagine gravar a proposta e, logo depois, chamar o destinatário. Se a API parar entre essas duas ações, a proposta já existe e ninguém sabe que ainda precisa enviá-la. No desenho de Kamil Grzybek, o comando grava a mudança e a mensagem de saída na mesma transação. O processador consulta essa **outbox** mais tarde e pode retomar o trabalho depois de reiniciar. [Integração entre módulos no projeto original](https://github.com/kgrzybek/modular-monolith-with-ddd/blob/91c8ef24b4cb6ef558c95d8267fa07d68c7059f8/README.md#37-modules-integration)

![Diagrama de sequência. O handler abre uma transação, processa o comando, grava a outbox e faz commit. O processador só busca as mensagens depois.](imagens/outbox-gravacao.png)

*Figura 1. Gravação na outbox. Kamil Grzybek, licença MIT.*

## 1. Aplique a etapa à solução

Continue na pasta `mymeetings-livro` do capítulo 7. Para o ensaio inteiro, use um projeto Compose novo. O volume fica separado dos ambientes dos exercícios anteriores. A API recebe uma porta local escolhida pelo Docker. Guarde as variáveis no terminal Bash.

```bash
export COMPOSE_PROJECT_NAME="mymeetings-cap08-ensaio-$(openssl rand -hex 5)"
export MYMEETINGS_HTTP_PORT=0

docker compose up -d --build

query_db() {
  docker compose exec -T postgres sh -ec '
    exec psql -X -v ON_ERROR_STOP=1 -At -U "$POSTGRES_USER" -d "$POSTGRES_DB" "$@"
  ' psql "$@"
}

ANTES="$(query_db -c 'SELECT scriptname, applied FROM app.migrationsjournal ORDER BY scriptname;')"
test "${ANTES%%|*}" = '001_create_module_schemas.sql'
printf '%s\n' "$ANTES"
```

Baixe o [anexo incremental do capítulo 8](arquivos/mymeetings-capitulo-08-postgresql.tar.gz) e salve ao lado de `MyMeetings.slnx`. Ele contém os arquivos completos desta etapa. Liste o conteúdo antes de extrair sobre a solução existente. Depois, repita o build para publicar o migrador com a migration `002`.

```bash
tar -tzf mymeetings-capitulo-08-postgresql.tar.gz
tar -xzf mymeetings-capitulo-08-postgresql.tar.gz

docker compose up -d --build

DEPOIS="$(query_db -c 'SELECT scriptname, applied FROM app.migrationsjournal ORDER BY scriptname;')"
test "$(printf '%s\n' "$DEPOIS" | head -n 1)" = "$ANTES"
test "$(printf '%s\n' "$DEPOIS" | wc -l | tr -d '[:space:]')" = 2
printf '%s\n' "$DEPOIS"
```

O histórico deve mostrar a linha original de `001` e uma linha nova de `002`. O migrador aplica a mudança ao banco já criado. O teste de prontidão agora verifica as quatro tabelas da etapa. Ao abrir o anexo no Zed, procure os arquivos abaixo.

| Arquivo | Onde entra no fluxo |
| --- | --- |
| `002_create_proposals_and_messages.sql` | Cria as tabelas nos schemas existentes, as chaves e os índices das filas. |
| `MeetingGroupProposed.cs` | Define o contrato que atravessa a fronteira. Ele carrega o ID da mensagem e o ID da proposta. |
| `PostgresProposalUnitOfWork.cs` | Mantém o lote por requisição e grava proposta e outbox com Npgsql na mesma transação. |
| `PostgresMeetingGroupProposalReader.cs` | Lista as propostas confirmadas no PostgreSQL para o membro da consulta. |
| `PostgresProposalOutbox.cs` | Lê mensagens pendentes e registra a confirmação de entrega. |
| `PostgresProposalInbox.cs` | Deduplica a chegada e grava a avaliação junto com a marca de processamento. |
| `ProposalDeliveryWorker.cs` | Usa um `BackgroundService` do host para entregar e processar neste laboratório. |

`Administration.Infrastructure` recebe o contrato de `Meetings.IntegrationEvents`. O código de Administration trabalha com suas próprias tabelas. A aplicação usa um único PostgreSQL, com os schemas que já criamos. As chaves estrangeiras da migration valem dentro de cada schema. O identificador que cruza os módulos via contrato liga as duas histórias.

## 2. Confirme a proposta e a outbox juntas

Abra `PostgresProposalUnitOfWork.cs`. Assim como no capítulo 7, `AddAsync` guarda a proposta no lote do comando. Durante o commit, o código abre uma conexão, começa a transação e usa o mesmo objeto `transaction` em ambos os INSERTs. Este é o trecho central. [Transações no Npgsql](https://www.npgsql.org/doc/basic-usage.html#transactions)

```csharp
await InsertProposalAsync(connection, transaction, proposal, cancellationToken);
await InsertOutboxAsync(connection, transaction, message, cancellationToken);
```

Só depois de processar o lote o código chama `transaction.CommitAsync`. Se o segundo INSERT falhar, a transação é descartada sem commit e a primeira inserção é revertida pelo PostgreSQL. O decorator também chama `Rollback` na Unit of Work para limpar o lote pendente. O ID só sai pelo POST quando a confirmação do banco termina.

Na migration, `outbox_messages.proposal_id` referencia a proposta, e seu índice único limita este fato de criação a uma mensagem por proposta. `message_id` identifica a mensagem de integração. O payload em `jsonb` traz os dados necessários a Administration, com o estado inicial da proposta ainda sob responsabilidade de Meetings. A entrega lê o ID criado no commit. Se precisar reenviar, vai usar esse mesmo ID. Um novo POST válido cria outra proposta, como estudamos no capítulo 6.

## 3. Confirme a entrega depois que a inbox gravar

No caminho superior do diagrama, o worker lê a outbox e passa o contrato à inbox de Administration. Nesta etapa, um worker no host faz o encaminhamento dentro do processo. O original usa um barramento e processadores de módulo. O laboratório conserva os mesmos pontos de gravação e pode demonstrar a falha com Docker e PostgreSQL. A seta de volta, com o resultado da avaliação, entra no capítulo seguinte.

![Diagrama original. A outbox de Meetings entrega ao barramento e à inbox de Administration. A outbox de Administration poderá enviar a decisão pelo caminho inverso.](imagens/outbox-inbox.jpg)

*Figura 2. Caminhos da outbox e da inbox entre os módulos. Kamil Grzybek, licença MIT.*

`ReceiveAsync` grava a notícia recebida em uma operação própria. A chave primária de `message_id` permite usar esta instrução. [INSERT e ON CONFLICT no PostgreSQL](https://www.postgresql.org/docs/18/sql-insert.html)

```sql
INSERT INTO administration.inbox_messages (message_id, proposal_id, payload)
VALUES (@message_id, @proposal_id, @payload)
ON CONFLICT (message_id) DO NOTHING
```

Quando o INSERT retorna, a inbox já registra o recebimento. Só então o worker pode preencher `meetings.outbox_messages.published_at`. Se parar entre as duas ações, ainda encontrará a mensagem pendente ao voltar. Pode enviá-la de novo e, graças à chave da inbox, o registro original segue único. A entrega admite repetição. A deduplicação protege o efeito que já foi registrado.

O processamento da inbox ainda tem um passo próprio. `ProcessNextAsync` abre uma transação e seleciona uma linha pendente com `FOR UPDATE SKIP LOCKED`. Ela fica reservada para esse processador até a transação terminar. Outro processador pode pegar uma linha pendente diferente. Dentro da mesma transação, Administration abre a avaliação em `ToVerify` e preenche `processed_at`. Se a gravação da pauta falhar, a marca de processamento é revertida e a mensagem pode voltar a ser processada. [Bloqueio de linhas no SELECT do PostgreSQL](https://www.postgresql.org/docs/18/sql-select.html#SQL-FOR-UPDATE-SHARE)

| Marco no banco | O que podemos afirmar |
| --- | --- |
| Proposta e outbox confirmadas em Meetings | A proposta existe e pode ser entregue. |
| Inbox em Administration e `published_at` vazio | A entrega foi recebida. Meetings ainda vai tentar confirmá-la. |
| `published_at` preenchido | O envio à inbox foi confirmado. A avaliação pode ainda estar pendente de processamento. |
| Pauta em `ToVerify` e `processed_at` preenchido | A avaliação foi aberta. A moderação pode tomar uma decisão em uma etapa posterior. |

## Exercícios

### Exercício 1 · Interrompa entre a entrega e a confirmação

No mesmo terminal do ensaio, execute o roteiro do anexo com Python 3. Use o projeto Compose descartável criado na seção 1. O script introduz temporariamente uma restrição que faz o segundo INSERT falhar. Ele remove essa restrição, cria outra proposta e recria apenas a API para simular a interrupção e a retomada.

```bash
python3 scripts/check-proposal-delivery.py
```

Veja as seis contagens que o roteiro imprime.

| Momento | Proposta | Outbox | Publicada | Inbox | Processada | Pauta |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Commit com worker pausado | 1 | 1 | 0 | 0 | 0 | 0 |
| Interrupção depois da entrega | 1 | 1 | 0 | 1 | 0 | 0 |
| Retomada com reentrega | 1 | 1 | 1 | 1 | 1 | 1 |

A primeira tentativa, com a falha forçada na outbox, deve retornar `500` e deixar as contagens totais de propostas e mensagens intactas. O cenário seguinte usa três modos de execução. Em `paused`, a API grava a proposta e o worker fica parado. Em `before-ack`, ele grava a inbox e encerra a entrega antes de confirmar a outbox. Em `all`, tudo volta a funcionar. O script confere o mesmo `received_at`, a mesma identidade da mensagem e uma única avaliação. Ele também recria a API mais uma vez e verifica que o GET de Meetings ainda mostra `InVerification`. Qual marco do quadro você pode afirmar nesse ponto? A avaliação foi aberta, e a decisão ainda está com Administration.

### Exercício 2 · Leia os dois registros pelo ID da proposta

Copie o ID de proposta impresso pelo roteiro e execute no mesmo terminal. A consulta usa a função `query_db` e examina o mesmo identificador nos dois schemas.

```bash
printf '%s\n' 'Cole o ID da proposta.'
read -r PROPOSTA_ID
if [[ $PROPOSTA_ID =~ ^[[:xdigit:]]{8}(-[[:xdigit:]]{4}){3}-[[:xdigit:]]{12}$ ]]; then
  query_db -c "
    SELECT o.proposal_id, o.message_id, o.published_at IS NOT NULL AS enviada,
           i.processed_at IS NOT NULL AS processada, a.status_code
    FROM meetings.outbox_messages AS o
    JOIN administration.inbox_messages AS i USING (message_id)
    JOIN administration.meetinggroupproposals AS a ON a.source_message_id = i.message_id
    WHERE o.proposal_id = '$PROPOSTA_ID'::uuid;"
else
  printf 'Informe o UUID completo da proposta.\n' >&2
fi
```

Espere uma linha com o ID da proposta, o ID da mensagem, `t`, `t` e `ToVerify`. A consulta junta os dados para inspecionar o laboratório. As operações do aplicativo passam pelo contrato de integração e escrevem no schema do módulo responsável.

### Exercício 3 · Reaplique o migrador e repita os testes anteriores

```bash
docker compose run --rm --no-deps migrator
test "$(query_db -c 'SELECT scriptname, applied FROM app.migrationsjournal ORDER BY scriptname;')" = "$DEPOIS"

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

O DbUp conserva as duas linhas do histórico. Os dez testes de domínio e os três de infraestrutura do capítulo 7 continuam passando. Estes últimos exercitam o lote em memória. As garantias de persistência, rollback e retomada do PostgreSQL são verificadas no primeiro exercício.

Ao terminar, use `docker compose down` no terminal do ensaio. Guarde os arquivos da solução para [implementar a aprovação em Administration](09%20-%20Autorize%20e%20aplique%20a%20aprova%C3%A7%C3%A3o.md).
