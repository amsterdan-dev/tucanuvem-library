# 16. Projete e reconstrua a consulta de cobranças

O extrato voltou a mostrar duas cobranças depois de uma manutenção. Antes da manutenção também havia duas. Isso basta para dizer a Lia que está tudo certo?

## Mapa do capítulo

- Identificar o histórico que governa uma cobrança e os dados que a consulta precisa mostrar.
- Materializar uma linha de leitura por cobrança e listar as cobranças por titular.
- Preencher a projeção do capítulo anterior e atualizá-la no commit dos novos eventos.
- Reconstruir a projeção em PostgreSQL sem repetir confirmações ou ativações.
- Testar no Docker o rollback de uma reconstrução incompleta e a recuperação após apagar a projeção.

## Lia quer ver suas cobranças

No [capítulo 15](15%20-%20Da%20cobran%C3%A7a%20%C3%A0%20assinatura%20ativa.md), cada `GET` de cobrança reencontrava o stream e reconstruía o agregado. Essa leitura funciona para um pedido individual. Imagine uma tela que lista as cobranças de todos os grupos que Lia criou. Ela precisa ordenar os registros e mostrar valor, data e situação. Para montar essa lista, a API agora consulta uma tabela já preparada para essa pergunta.

![Quadro original de Event Storming de Payments, com os fluxos de cobrança e confirmação.](imagens/event-storming-payments-alta-resolucao.jpg)

*Figura 1. Quadro de Event Storming de Payments. Kamil Grzybek, licença MIT.*

O autor usa um projetor que consome eventos e atualiza um modelo de leitura consultado por titular. Nosso laboratório usa PostgreSQL para o histórico e para essa projeção. A atualização é síncrona e fica na mesma transação que grava os eventos de cada cobrança. Com isso, uma consulta iniciada depois da resposta do comando já pode ler a mudança confirmada. A entrega de uma ativação a Meetings continua assíncrona, pois o consumidor tem outra responsabilidade. [Event Sourcing no projeto original](https://github.com/kgrzybek/modular-monolith-with-ddd/blob/91c8ef24b4cb6ef558c95d8267fa07d68c7059f8/README.md#315-event-sourcing) · [Projetor de cobranças do autor](https://github.com/kgrzybek/modular-monolith-with-ddd/blob/91c8ef24b4cb6ef558c95d8267fa07d68c7059f8/src/Modules/Payments/Application/Subscriptions/GetSubscriptionPayments/SubscriptionPaymentsProjector.cs)

## 1. Separe a decisão da consulta

O comando que confirma o pagamento ainda carrega o histórico e chama `SubscriptionPayment.Replay`. Ele precisa considerar a referência já usada para decidir se pode confirmar. A consulta usa outras informações. Ela lê `payments.subscription_charge_projection`, que tem uma linha por cobrança, com o grupo, o titular, o valor, a moeda, a situação e os horários. A coluna `last_version` registra até onde aquela linha representa o histórico.

| Pergunta da aplicação | De onde vem a resposta |
| --- | --- |
| Esta confirmação pode virar um novo evento? | Do agregado reconstruído a partir do stream, consultado pela escrita. |
| Quais cobranças pertencem à pessoa que entrou? | Da consulta à projeção usando o ID da conta da sessão. |
| O grupo pode agendar um novo encontro? | Do prazo que Meetings recebeu pelo seu fluxo de integração. |

O novo `GET /api/payments/subscription-charges` retorna a lista do titular. O `GET /api/payments/groups/{groupId}/subscription-charge` mantém a rota do capítulo 15 para o detalhe. A ordenação da lista usa `charged_at DESC, charge_id`. O segundo campo resolve empates; o índice começa por `payer_id` para atender ao filtro por titular. O servidor obtém esse ID da sessão, e cada pessoa só lê as próprias cobranças. A consulta individual ainda verifica a autoria do grupo pela fachada de Meetings.

## 2. Transforme eventos em linhas de leitura

A view `payments.subscription_charges_from_events` é a transformação comum. O evento `subscription-charged`, de versão 1, fornece titular, grupo, preço e data da cobrança. Um `LEFT JOIN` procura `subscription-payment-confirmed`, de versão 2. Quando há confirmação, a linha se torna `paid` e contém `paid_at` e `valid_until`. Sem confirmação, fica `pending`. Os instantes no JSON podem trazer sete dígitos de fração de segundo. O modelo de leitura trunca a fração para microssegundos antes de convertê-la para `timestamptz`. Esse é o mesmo grau de precisão usado pela resposta do comando e pelo PostgreSQL para os prazos em Meetings. [Tipos de data e hora no PostgreSQL 18](https://www.postgresql.org/docs/18/datatype-datetime.html)

| Operação | Como usa a transformação |
| --- | --- |
| A migration `010_create_subscription_charge_projection.sql` preenche cobranças antigas. | Lê todos os históricos já gravados e insere as linhas correspondentes. |
| A criação ou confirmação de uma cobrança atualiza o modelo de leitura. | Busca só a cobrança alterada na view e faz `INSERT ... ON CONFLICT DO UPDATE` antes do commit dos eventos. |
| O comando de reconstrução refaz o modelo de leitura. | Lê a view por inteiro e substitui todas as linhas da projeção. |

O `GET` consulta a tabela projetada, então não executa o join dos eventos a cada chamada. A view executa a transformação durante a atualização da projeção. A tabela materializada por código e a view são duas coisas distintas. Uma armazena resultados para a leitura. A outra descreve como derivar os resultados a partir dos eventos.

```csharp
await AppendAsync(connection, transaction, chargeId, 2, ConfirmedKind, confirmed, cancellationToken);
await projection.RefreshAsync(connection, transaction, chargeId, cancellationToken);
```

As duas operações recebem a mesma transação. Se a projeção rejeitar a linha, a confirmação, o recibo e a outbox também ficam sem commit. É o custo de fazer uma projeção síncrona. O comando passa a depender do sucesso do write model e do read model local. O autor escolheu um projetor assíncrono, em que a consulta pode atrasar e o projetor tem um ciclo de recuperação próprio. Aqui mantemos o caso pequeno para observar as garantias do mesmo PostgreSQL antes de precisar de um processamento separado.

## Um erro que preserva o tamanho do extrato

Imagine que a cobrança 41 seja de Lia e esteja confirmada. A 52 é de Rui e continua pendente. Se a reconstrução associar 41 a Rui e 52 a Lia, a quantidade de linhas, de pagamentos e de pendências continuará exatamente igual.

Antes de reconstruir, guarde para cada linha o identificador, a conta, o grupo e o estado. Ordene pelo identificador. Em outra consulta conte os fatos que deram origem à lista. Compare as mesmas duas coisas depois da reconstrução. Se só a ordem de retorno mudou, a ordenação elimina esse ruído. Se alguém pagou outra vez, o histórico mudou.

Depois de extrair o anexo no exercício 1, abra `scripts/check-subscription-projection.py` e procure `snapshot`. Até lá, conserve os arquivos do capítulo 15 para criar os dados da experiência. A comparação das linhas serve para detectar a troca. A contagem separada protege contra a criação de novos fatos durante uma leitura do passado. Num serviço recebendo pagamentos ao mesmo tempo, teríamos ainda de fixar até qual evento comparar. Aqui a bancada é isolada.

## 3. Reconstrua sem repetir o pagamento

O comando de operador `rebuild-subscription-charges` abre uma transação, trava a tabela de eventos em `SHARE ROW EXCLUSIVE`, apaga as linhas antigas da projeção e as reinsere pela view. O bloqueio espera uma escrita de eventos em andamento e impede novos `INSERT` de eventos até o fim do rebuild. Ele também impede que duas reconstruções mantenham esse bloqueio ao mesmo tempo. A ordem de acesso é a mesma das escritas do módulo. Primeiro vêm os eventos, depois a projeção. [LOCK TABLE no PostgreSQL 18](https://www.postgresql.org/docs/18/sql-lock.html) · [Bloqueios de tabela e leituras no PostgreSQL 18](https://www.postgresql.org/docs/18/explicit-locking.html#LOCKING-TABLES)

```sql
LOCK TABLE payments.subscription_events IN SHARE ROW EXCLUSIVE MODE;
DELETE FROM payments.subscription_charge_projection;
INSERT INTO payments.subscription_charge_projection
    (charge_id, group_id, payer_id, amount_in_cents, currency, status, charged_at, paid_at, valid_until, last_version)
SELECT charge_id, group_id, payer_id, amount_in_cents, currency, status, charged_at, paid_at, valid_until, last_version
FROM payments.subscription_charges_from_events;
```

Os três comandos rodam dentro de uma transação. O `DELETE` de uma reconstrução normal fica invisível para uma consulta que ainda lê o estado confirmado anterior. Quando o commit termina, novas consultas veem as linhas recompostas. Se a reinserção falhar, o PostgreSQL desfaz o `DELETE`. A reconstrução escreve exclusivamente na projeção. As confirmações e as mensagens da outbox mantêm os IDs originais. Por isso reconstruir a lista duas vezes não repete o pagamento nem envia novamente a ativação.

Esse desenho segura novas gravações durante o rebuild inteiro. Ele cabe no volume do laboratório. Um acervo grande pode exigir uma projeção paralela, uma posição de corte e a aplicação dos eventos que chegaram após esse corte. O agrupamento dos dois estados de cobrança pelo número da versão funciona para o ciclo inicial deste livro. Para acrescentar novos eventos, vamos evoluir a transformação junto com os testes de reconstrução.

## Exercício 1 · Preencha a projeção a partir do capítulo 15

Continue na pasta `mymeetings-livro` com os arquivos do capítulo 15. Execute os quatro blocos no mesmo Bash com Docker com Compose. O primeiro bloco cria um ambiente descartável e roda o roteiro anterior. Ele deixa uma cobrança paga e outra pendente no banco. Use o histórico para prever quais IDs, grupos, titulares, situações e versões a migration deve gerar. Neste ponto, cada cobrança tem a abertura na versão 1 e só o pagamento acrescenta a versão 2.

```bash
COMPOSE_PROJECT_NAME="mymeetings-cap10-ensaio-cap11-cap12-cap13-cap14-cap15-cap16-$(./m hex 5)" || exit 1
export COMPOSE_PROJECT_NAME
export COMPOSE_FILE=compose.yaml
export MYMEETINGS_HTTP_PORT=0
export MYMEETINGS_MAIL_PORT=0
export MYMEETINGS_WORKER_MODE=all
export MYMEETINGS_SUBSCRIPTION_WORKER_MODE=all

docker compose up -d --build
./m lab scripts/check-subscription-payments.py

query_db() {
  docker compose exec -T postgres sh -ec '
    exec psql -X -v ON_ERROR_STOP=1 -At -U "$POSTGRES_USER" -d "$POSTGRES_DB" "$@"
  ' psql "$@"
}

ESPERADO="$(query_db -c "
  SELECT charge_id, payload ->> 'GroupId', payload ->> 'PayerId',
         CASE WHEN ultima = 2 THEN 'paid' ELSE 'pending' END, ultima
  FROM (
    SELECT charge_id, payload, version, max(version) OVER (PARTITION BY charge_id) AS ultima
    FROM payments.subscription_events
  ) AS fatos
  WHERE version = 1 ORDER BY charge_id;")"
BANCO="$(docker compose ps -q postgres)"
EVENTOS_ANTES="$(query_db -c 'SELECT charge_id, version, kind, payload FROM payments.subscription_events ORDER BY charge_id, version;')"
HISTORICO_ANTES="$(query_db -c 'SELECT scriptname, applied FROM app.migrationsjournal ORDER BY scriptname;')"
(
  set -e
  trap 'echo "Confira o banco e o histórico de migrações." >&2' ERR
  test -n "$BANCO"
  test -n "$EVENTOS_ANTES"
  test -n "$ESPERADO"
  test "$(printf '%s\n' "$HISTORICO_ANTES" | wc -l | tr -d '[:space:]')" = 9
)
```

Baixe o [anexo incremental do capítulo 16](arquivos/mymeetings-capitulo-16-projecao-de-cobrancas.tar.gz) ao lado de `MyMeetings.slnx`. O anexo introduz a projeção e passa a servir as consultas pela nova tabela. A migration lê o histórico já existente para preenchê-la antes de subir a nova versão da API.

```bash
./m tar -tzf mymeetings-capitulo-16-projecao-de-cobrancas.tar.gz
./m tar -xzf mymeetings-capitulo-16-projecao-de-cobrancas.tar.gz

docker compose stop api
docker compose up -d --build
HISTORICO_DEPOIS="$(query_db -c 'SELECT scriptname, applied FROM app.migrationsjournal ORDER BY scriptname;')"
(
  set -e
  trap 'echo "Confira o banco e o histórico de migrações." >&2' ERR
  test "$(docker compose ps -q postgres)" = "$BANCO"
  test "$(query_db -c 'SELECT charge_id, group_id, payer_id, status, last_version
    FROM payments.subscription_charge_projection ORDER BY charge_id;')" = "$ESPERADO"
  test "$(query_db -c 'SELECT charge_id, version, kind, payload FROM payments.subscription_events ORDER BY charge_id, version;')" = "$EVENTOS_ANTES"
  test "$(query_db -c "SELECT count(*) FROM payments.subscription_charge_projection WHERE status = 'paid' AND last_version = 2;")" = 1
  test "$(query_db -c "SELECT count(*) FROM payments.subscription_charge_projection WHERE status = 'pending' AND last_version = 1;")" = 1
  test "$(printf '%s\n' "$HISTORICO_DEPOIS" | head -n 9)" = "$HISTORICO_ANTES"
  test "$(printf '%s\n' "$HISTORICO_DEPOIS" | wc -l | tr -d '[:space:]')" = 10
  printf '%s\n' "$HISTORICO_DEPOIS"
)
```

## Exercício 2 · Prove rollback e reconstrução do zero

O roteiro cria duas cobranças de um titular e outra de uma conta diferente. Primeiro confere a listagem e o detalhe pela API. Depois acrescenta uma restrição temporária à tabela da projeção no banco descartável. Ela recusa a reinserção durante o rebuild. O teste confirma que a lista anterior continua disponível e remove a restrição. Por fim, ele apaga somente as linhas da projeção de propósito e exige que a lista fique vazia. Uma repetição do `PUT` da cobrança paga e uma consulta à ativação ainda funcionam, pois dependem do stream e de Meetings.

```bash
./m lab scripts/check-subscription-projection.py
query_db -c 'SELECT status, last_version, count(*) FROM payments.subscription_charge_projection GROUP BY status, last_version ORDER BY status;'
docker compose run --rm --no-deps migrator
(
  set -e
  trap 'echo "Confira o banco e o histórico de migrações." >&2' ERR
  test "$(query_db -c 'SELECT scriptname, applied FROM app.migrationsjournal ORDER BY scriptname;')" = "$HISTORICO_DEPOIS"
)
```

O script Python envia um único pedido `rebuild-pair` ao Bash. Em `scripts/lab.sh`, procure os dois processos em segundo plano e os dois `wait`. O canal só recebe a resposta depois que ambos terminam.

Como provar que houve disputa? Uma sessão do teste segura a projeção em modo `SHARE`, adiando o primeiro `DELETE`. A primeira reconstrução já conseguiu o bloqueio dos eventos. A segunda precisa esperar. Em `pg_locks`, `1|1` indica um bloqueio concedido e um em espera no modo esperado para os eventos. A sessão do teste fecha, a primeira reconstrução conclui e a segunda pode avançar. Confira a mesma quantidade recuperada nas duas saídas. O teste compara as respostas HTTP e as linhas de banco antes e depois, incluindo o histórico de eventos, os recibos, a outbox e a ativação em Meetings. O comando que o roteiro usa para reconstruir é `docker compose exec -T api dotnet MyMeetings.Api.dll rebuild-subscription-charges`. Em operação, execute-o com a projeção existente para que a troca inteira aconteça em um commit.

## Exercício 3 · Rode as suítes em Release

Os testes unitários anteriores continuam cobrindo o replay do agregado, as confirmações repetidas e o prazo de vigência. O roteiro Docker anterior exercita a nova projeção no banco real.

```bash
docker run --rm \
  --mount "type=bind,source=$PWD,target=/referencia,readonly" \
  mcr.microsoft.com/dotnet/sdk:10.0.405 sh -ec '
    mkdir /tmp/mymeetings
    cp -R /referencia/global.json /referencia/src /referencia/tests /tmp/mymeetings/
    cd /tmp/mymeetings
    dotnet test tests/MyMeetings.Payments.Domain.Tests \
      --configuration Release -p:NuGetAuditMode=all
    dotnet test tests/MyMeetings.Meetings.Domain.Tests \
      --configuration Release -p:NuGetAuditMode=all
    dotnet test tests/MyMeetings.Meetings.Infrastructure.Tests \
      --configuration Release -p:NuGetAuditMode=all
  '
docker compose down
```

Espere 45 testes nas três suítes. No [próximo capítulo](17%20-%20Renove%20a%20assinatura%20e%20respeite%20o%20vencimento.md), vamos evoluir a assinatura para lidar com renovação e expiração, ligando os novos fatos à validade que Meetings usa para permitir o agendamento.
