# 8. Leve a proposta de Meetings até Administration

A moderação guardou o aviso sobre a proposta de Lia. Antes de chegar a confirmação de recebimento, o programa parou. Se a equipe que enviou o aviso tentar de novo, Lia terá duas avaliações?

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
COMPOSE_PROJECT_NAME="mymeetings-cap08-ensaio-$(./m hex 5)" || exit 1
export COMPOSE_PROJECT_NAME
export MYMEETINGS_HTTP_PORT=0

docker compose up -d --build

query_db() {
  docker compose exec -T postgres sh -ec '
    exec psql -X -v ON_ERROR_STOP=1 -At -U "$POSTGRES_USER" -d "$POSTGRES_DB" "$@"
  ' psql "$@"
}

ANTES="$(query_db -c 'SELECT scriptname, applied FROM app.migrationsjournal ORDER BY scriptname;')"
(
  [[ $ANTES == 001_create_module_schemas.sql\|?* && $ANTES != *$'\n'* ]] ||
    { echo 'Esperava somente a migration 001 com data. Confira o volume.' >&2; exit 1; }
  printf '%s\n' "$ANTES"
)
```

Se aparecer a mensagem de erro, pare aqui. Os parênteses limitam o `exit` à conferência e preservam as variáveis e a função do seu terminal. Uma impressão incondicional do histórico esconderia o código de erro de uma comparação anterior.

Antes de abrir a solução, escreva no papel as duas operações que precisam terminar juntas. Desenhe uma chave ao redor delas. Deixe de fora o que pode acontecer mesmo que a equipe de moderação esteja indisponível. Guarde a resposta até a seção 2.

Baixe o [anexo incremental do capítulo 8](arquivos/mymeetings-capitulo-08-postgresql.tar.gz) e salve ao lado de `MyMeetings.slnx`. Ele contém os arquivos completos desta etapa. Liste o conteúdo antes de extrair sobre a solução existente. Depois, repita o build para publicar o migrador com a migration `002`.

```bash
docker run --rm --network none --user "$(id -u):$(id -g)" -v "$PWD:/work" -w /work mcr.microsoft.com/dotnet/sdk:10.0.405 tar -tzf mymeetings-capitulo-08-postgresql.tar.gz
docker run --rm --network none --user "$(id -u):$(id -g)" -v "$PWD:/work" -w /work mcr.microsoft.com/dotnet/sdk:10.0.405 tar -xzf mymeetings-capitulo-08-postgresql.tar.gz

docker compose up -d --build

DEPOIS="$(query_db -c 'SELECT scriptname, applied FROM app.migrationsjournal ORDER BY scriptname;')"
(
  [[ -n $ANTES && $ANTES != *$'\n'* &&
     $DEPOIS == "$ANTES"$'\n'002_create_proposals_and_messages.sql\|?* &&
     $DEPOIS != *$'\n'*$'\n'* ]] ||
    { echo 'Histórico divergente. Confira a linha 001 original e a única inclusão 002.' >&2; exit 1; }
  printf '%s\n' "$DEPOIS"
)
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

## A menor gravação que permite tentar de novo

Compare seu rascunho com `PostgresProposalUnitOfWork`. Chame a proposta de P e o aviso de M. Se gravar só P e a máquina parar, ninguém sabe que ainda precisa avisar a moderação. Se gravar só M, alguém poderá tentar avaliar um pedido que nunca existiu. A transação local precisa conservar o par ou desfazer as duas escritas. A conversa com o destinatário fica para depois.

Na segunda tentativa, envie **o mesmo M**. O identificador P conta a história do pedido. M distingue esta comunicação de outras que também falarão de P. Procure M na entrada e compare `received_at` antes e depois da repetição. Uma contagem de um recibo também seria compatível com apagar a linha e inserir outra. Preservar o primeiro instante ajuda a detectar esse engano.

A saída pode continuar pendente enquanto a entrada já existe. Falta a confirmação no remetente. Mesmo a entrada confirmada ainda precisa ser processada para abrir a avaliação. No ensaio, confira separadamente recebimento, processamento e presença de P na pauta. Por fim, recrie a API. Desta vez P continua disponível porque a gravação sobreviveu ao processo.

![A proposta e o aviso são gravados juntos. Se o aviso chegar de novo, o recibo anterior é preservado. O envio pode então ser confirmado.](imagens/percurso-08.png)

*Encontros · Tucanuvem. A menor gravação que permite tentar de novo*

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

### Quem controla o ensaio

O programa que faz os pedidos HTTP também precisa recriar a API entre duas medições. Se instalássemos o cliente Docker dentro dele e lhe déssemos acesso ao serviço Docker da sua máquina, um exercício de HTTP passaria a controlar a máquina inteira. Por isso dividimos o trabalho.

Abra `scripts/lab.sh`. O Bash identifica a rede pelo banco, que fica de pé enquanto a API reinicia. A imagem definida por `scripts/Dockerfile.lab` leva Python, `psql` e OpenSSL para essa rede. Lá dentro, `api:8080` continua sendo o endereço do serviço mesmo depois de trocar o contêiner. No seu terminal, a mesma API é alcançada pela porta publicada.

`scripts/lab.py` pede ações curtas pelo canal de saída. O `case` do Bash aceita operações conhecidas, como consultar o log ou recriar a API. O Bash devolve o código de saída e os tamanhos em bytes do resultado e do diagnóstico. Assim um log de várias linhas continua sendo uma única resposta. Quando um pagamento for recusado, o cliente poderá conferir o motivo sem perder a comunicação. Você pode acompanhar a regra de negócio em `check-proposal-delivery.py` sem instalar ferramentas nem passar o socket do Docker ao cliente. Use somente o banco descartável do exercício.

No mesmo terminal do ensaio, execute o roteiro do anexo com Python dentro do Docker. Use o projeto Compose descartável criado na seção 1. O script introduz temporariamente uma restrição que faz o segundo INSERT falhar. Ele remove essa restrição, cria outra proposta e recria apenas a API para simular a interrupção e a retomada.

```bash
bash scripts/lab.sh scripts/check-proposal-delivery.py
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

O DbUp conserva as duas linhas do histórico. Os dez testes de domínio e os três de infraestrutura do capítulo 7 continuam passando. Estes últimos exercitam o lote em memória. As garantias de persistência, rollback e retomada do PostgreSQL são verificadas no primeiro exercício.

Ao terminar, use `docker compose down` no terminal do ensaio. Guarde os arquivos da solução para [implementar a aprovação em Administration](09%20-%20Autorize%20e%20aplique%20a%20aprova%C3%A7%C3%A3o.md).

Antes de passar ao próximo capítulo, complete o atalho que usaremos para abrir os pacotes. Para repetir a inspeção, use `./m tar -tzf arquivo.tar.gz`. Para extrair, troque `-t` por `-x`. O roteiro `bash scripts/lab.sh scripts/check-proposal-delivery.py` pode ser repetido em um novo ensaio com `./m lab scripts/check-proposal-delivery.py`. Insira no `case` de `m`, antes de `*)`.

```bash
# Encontros · comando
  tar) "${work[@]}" --network none "$sdk" tar "$@" ;;
  lab) bash scripts/lab.sh "$@" ;;
```
