# 17. Renove a assinatura e respeite o vencimento

A assinatura termina no dia 20, exatamente ao meio-dia. Lia pagou a renovação no dia 15. Se os dias que ela já comprou desaparecerem, será melhor deixar para pagar no último minuto?

## Mapa do capítulo

- Calcular a renovação antes e depois do vencimento da assinatura.
- Preservar a cobrança inicial e abrir uma cobrança própria para cada renovação.
- Coordenar as renovações de um grupo e reconhecer pagamentos repetidos.
- Bloquear novos agendamentos quando a validade acaba e reabilitar o grupo após a confirmação.
- Testar a passagem de tempo e a reconstrução da projeção no Docker.

## O prazo de Lia está chegando ao fim

No [capítulo 16](16%20-%20Projete%20e%20reconstrua%20a%20consulta%20de%20cobran%C3%A7as.md), Lia conseguia consultar suas cobranças e o grupo podia agendar enquanto a assinatura estivesse ativa. Agora ela pode pagar antes do vencimento e aproveitar os dias restantes. Se deixar o prazo acabar, só poderá voltar a agendar depois de confirmar a renovação e de Meetings receber o novo prazo.

![Quadro de Event Storming de Payments do projeto original, com os fluxos de cobrança e assinatura.](imagens/event-storming-payments-alta-resolucao.jpg)

*Figura 1. Quadro de Event Storming de Payments. Kamil Grzybek, licença MIT.*

No projeto do autor, a renovação segue uma cobrança de renovação própria. O cálculo prolonga o prazo vigente quando a assinatura ainda está ativa e usa o momento atual quando já venceu. O código original calcula a duração em meses. Neste livro continuamos com o ciclo fixo de 30 dias e o preço de laboratório de R$ 49,90 por cobrança, para variar só o comportamento da renovação. [Agregado de assinatura original](https://github.com/kgrzybek/modular-monolith-with-ddd/blob/91c8ef24b4cb6ef558c95d8267fa07d68c7059f8/src/Modules/Payments/Domain/Subscriptions/Subscription.cs) · [Calculadora de validade original](https://github.com/kgrzybek/modular-monolith-with-ddd/blob/91c8ef24b4cb6ef558c95d8267fa07d68c7059f8/src/Modules/Payments/Domain/Subscriptions/SubscriptionDateExpirationCalculator.cs)

## 1. Calcule o novo prazo na confirmação

Uma cobrança pendente representa um pedido de renovação. O calendário muda no pagamento confirmado. Se o período atual termina no dia 20 e Lia paga no dia 15, o novo período começa onde o anterior termina, no dia 20. Se Lia paga no dia 25, o novo período começa no dia 25. Em ambos os casos o prazo calculado fica gravado no evento `SubscriptionPaymentConfirmed`. O mesmo evento, ao ser reconstruído amanhã ou daqui a um mês, retorna a data que foi decidida naquele instante.

```csharp
var paidAt = now.ToUniversalTime();
var periodStart = currentValidUntil is { } end && end > paidAt
    ? end.ToUniversalTime()
    : paidAt;
return (ConfirmationOutcome.Confirmed, new(confirmationId, paidAt, periodStart.AddDays(30)));
```

A confirmação consulta o histórico de Payments para achar o maior `ValidUntil` já gravado para o grupo. Meetings recebe a validade calculada. Assim Payments consegue decidir mesmo quando a mensagem de uma confirmação anterior ainda está na outbox. O teste de domínio cobre prazo vencido, pagamento no instante do vencimento e dias ainda disponíveis. Ele também restaura uma renovação confirmada e verifica que a mesma referência não acrescenta outro período. [TimeProvider no .NET 10](https://learn.microsoft.com/en-us/dotnet/api/system.timeprovider?view=net-10.0)

## 2. Preserve cada cobrança e coordene as renovações

O `GET` da cobrança inicial preserva o registro da primeira compra. Uma renovação tem UUID próprio, escolhido pelo cliente para poder repetir o pedido após perder a resposta. O titular deve reutilizar o mesmo UUID até obter a confirmação da API. A listagem de cobranças inclui a inicial e as renovações, com `isRenewal` identificando a origem.

| Operação | Comportamento |
| --- | --- |
| `PUT /api/payments/groups/{groupId}/subscription-renewals/{renewalId}` | Cria a cobrança com `201`. Repetir o UUID da mesma renovação devolve `200` e o registro existente. |
| `GET /api/payments/groups/{groupId}/subscription-renewals/{renewalId}` | Mostra a renovação ao titular ou devolve `404` se ela estiver fora daquele grupo ou titular. |
| Pedido de uma nova renovação sem pagamento inicial ou com outra renovação pendente | Recebe `409`. |
| `confirm-subscription-payment` no operador do laboratório | Confirma uma cobrança pelo seu ID. Reusar a referência válida preserva os eventos e o prazo existentes. |

A migration troca a restrição de uma cobrança por grupo por um índice único parcial que abrange somente as cobranças iniciais. A chave primária por `charge_id` continua representando a identidade de **toda** cobrança. O novo indicador `is_renewal` é `false` para os registros históricos. A view do capítulo 16 aplica o mesmo padrão ao reler eventos anteriores que ainda não tinham `IsRenewal`. [Índices parciais no PostgreSQL 18](https://www.postgresql.org/docs/18/indexes-partial.html)

Pensar em uma renovação por vez evita que o cliente abra duas cobranças pendentes com cliques repetidos. A operação de criar uma renovação trava a linha da cobrança inicial do grupo, verifica a situação e só então cria outro stream. A confirmação de qualquer cobrança daquele grupo usa o mesmo bloqueio. Uma confirmação que ficou esperando usa uma nova consulta depois de obter a linha. Ela recebe o prazo mais recente antes de calcular a prorrogação. O UUID cuida do retry de um pedido conhecido. O bloqueio protege a regra quando chegam dois pedidos com UUIDs diferentes. [Bloqueios de linha no PostgreSQL 18](https://www.postgresql.org/docs/18/explicit-locking.html#LOCKING-ROWS)

### O banco de ontem ainda parece pronto?

Na versão 010, as tabelas de cobrança já existiam. Perguntar apenas o nome delas deixaria o balcão abrir com uma versão que não sabe distinguir a primeira cobrança de uma renovação. Abra `DatabaseReadinessCheck.cs` no anexo. Localize as duas colunas `is_renewal` e os índices que limitam a cobrança inicial. A consulta exige os dois campos booleanos obrigatórios e os nomes dos dois índices antes de aceitar tráfego.

A presença desses objetos é uma verificação rápida. Para confirmar a regra, examine também o predicado de cada índice na migration 011 e execute o exercício de renovação. A aula 22 retira temporariamente um dos nomes em um banco descartável para testar a mudança da prontidão.

## O segundo que separa duas decisões

Considere o mesmo fuso em todas as linhas. Antes de consultar o código, marque de onde você começaria a contar o novo período.

| Confirmação do pagamento | Início do período renovado | Por quê |
| --- | --- | --- |
| Dia 15, ao meio-dia | Dia 20, ao meio-dia | Ainda restavam cinco dias pagos |
| Dia 20, um segundo antes do meio-dia | Dia 20, ao meio-dia | Aquele segundo ainda pertence ao período atual |
| Dia 20, ao meio-dia | O próprio instante do pagamento | O período anterior já terminou |
| Dia 25, ao meio-dia | Dia 25, ao meio-dia | Os cinco dias sem cobertura ficaram para trás |

No limite exato, “fim anterior” e “agora” têm o mesmo valor. Olhar apenas a nova data não revela se o período antigo ainda valia. Teste também `IsActive` um instante antes e no limite, antes de registrar a renovação.

Repita o mesmo identificador de renovação enquanto a cobrança está pendente e depois tente um identificador novo. O primeiro recupera o pedido. O segundo tenta abrir outra cobrança e encontra a pendência. Mantenha o relógio de estudo configurado até concluir o exercício 2.

## 3. Faça o vencimento aparecer em Meetings

`GroupSubscriptionPeriod.IsActive` compara `now < validUntil`. No instante da validade, o grupo aparece como inativo para novos agendamentos. A regra usa o instante do pedido de agendamento. A passagem do tempo basta para essa regra. O registro da assinatura e a agenda continuam armazenados. Os encontros já agendados e suas inscrições continuam consultáveis. A criação de um novo encontro recebe `409` até Meetings aplicar o prazo de uma renovação confirmada.

Payments grava confirmação, projeção e outbox no mesmo commit. Meetings aplica o novo prazo usando `GREATEST` com a validade que já conhece. Se uma mensagem antiga chegar depois de uma com prazo maior, o grupo mantém o maior prazo. Se a mesma mensagem voltar, a inbox reconhece o ID já recebido. O pagamento continua sendo confirmado no simulador dentro do container. A comunicação entre módulos continua representada pelas mensagens.

Para testar o vencimento, o arquivo `compose.subscription-clock.yaml` permite avançar o relógio injetado nos casos de uso. Ele é aplicado só no exercício. O PostgreSQL conserva os eventos e os prazos gravados. A API recriada usa o relógio avançado para tomar as decisões que tomaria 61 dias depois. O roteiro entra novamente após a recriação. Em execução normal, a configuração base usa o relógio do sistema.

## Exercício 1 · Preserve histórico e projeção na migration

Continue na pasta `mymeetings-livro` com os arquivos do capítulo 16. Use o mesmo terminal Bash, Docker com Compose. O projeto Compose é descartável. O primeiro bloco sobe o ambiente antigo e roda o fluxo do capítulo 15 sobre a projeção do capítulo 16. Ele deixa uma cobrança paga e outra pendente para conferir depois da migration.

```bash
COMPOSE_PROJECT_NAME="mymeetings-cap10-ensaio-cap11-cap12-cap13-cap14-cap15-cap16-cap17-$(./m hex 5)" || exit 1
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

BANCO="$(docker compose ps -q postgres)"
EVENTOS_ANTES="$(query_db -c 'SELECT charge_id, version, kind, payload FROM payments.subscription_events ORDER BY charge_id, version;')"
COBRANCAS_ANTES="$(query_db -c 'SELECT charge_id, status, valid_until FROM payments.subscription_charge_projection ORDER BY charge_id;')"
HISTORICO_ANTES="$(query_db -c 'SELECT scriptname, applied FROM app.migrationsjournal ORDER BY scriptname;')"
(
  set -e
  trap 'echo "Confira o banco e o histórico de migrações." >&2' ERR
  test -n "$BANCO"
  test -n "$EVENTOS_ANTES"
  test -n "$COBRANCAS_ANTES"
  test "$(printf '%s\n' "$HISTORICO_ANTES" | wc -l | tr -d '[:space:]')" = 10
)
```

Baixe o [anexo incremental do capítulo 17](arquivos/mymeetings-capitulo-17-renovacoes.tar.gz) ao lado de `MyMeetings.slnx`. Ele introduz o comando de renovação, a migration `011_allow_subscription_renewals.sql`, a nova rota e o relógio do laboratório. Aplique os arquivos e confirme que os mesmos eventos e as mesmas cobranças continuam no banco.

```bash
./m tar -tzf mymeetings-capitulo-17-renovacoes.tar.gz
./m tar -xzf mymeetings-capitulo-17-renovacoes.tar.gz

export COMPOSE_FILE=compose.yaml:compose.subscription-clock.yaml
export MYMEETINGS_BUSINESS_CLOCK_OFFSET_DAYS=0
docker compose stop api
docker compose up -d --build
HISTORICO_DEPOIS="$(query_db -c 'SELECT scriptname, applied FROM app.migrationsjournal ORDER BY scriptname;')"
(
  set -e
  trap 'echo "Confira o banco e o histórico de migrações." >&2' ERR
  test "$(docker compose ps -q postgres)" = "$BANCO"
  test "$(query_db -c 'SELECT charge_id, version, kind, payload FROM payments.subscription_events ORDER BY charge_id, version;')" = "$EVENTOS_ANTES"
  test "$(query_db -c 'SELECT charge_id, status, valid_until FROM payments.subscription_charge_projection ORDER BY charge_id;')" = "$COBRANCAS_ANTES"
  test "$(query_db -c 'SELECT count(*) FROM payments.subscription_charge_projection WHERE is_renewal;')" = 0
  test "$(printf '%s\n' "$HISTORICO_DEPOIS" | head -n 10)" = "$HISTORICO_ANTES"
  test "$(printf '%s\n' "$HISTORICO_DEPOIS" | wc -l | tr -d '[:space:]')" = 11
  printf '%s\n' "$HISTORICO_DEPOIS"
)
```

## Exercício 2 · Antecipe, deixe vencer e reative

O roteiro confirma a cobrança inicial, agenda um encontro e cria uma renovação antecipada. Ele verifica que outro UUID é recusado enquanto essa cobrança está pendente. A confirmação preserva os dias restantes e acrescenta 30 dias ao prazo vigente. Em seguida o teste recria a API com o relógio adiantado. A agenda anterior ainda abre, mas um novo agendamento recebe `409`, inclusive enquanto a renovação tardia está pendente. Uma barreira libera os dois clientes para enviarem pedidos com UUIDs diferentes. Confira as respostas `201` e `409`. Elas comprovam que apenas um abriu a cobrança. Para observar o momento em que uma transação espera por outra, precisamos olhar os bloqueios no banco, como fizemos na aula 16. A barreira por si só sincroniza a partida dos clientes. A confirmação inaugura um novo período de 30 dias e, após a entrega, o novo agendamento recebe `201`.

```bash
./m lab scripts/check-subscription-renewals.py
query_db -c 'SELECT group_id, is_renewal, status, valid_until FROM payments.subscription_charge_projection ORDER BY group_id, charged_at;'
docker compose run --rm --no-deps migrator
(
  set -e
  trap 'echo "Confira o banco e o histórico de migrações." >&2' ERR
  test "$(query_db -c 'SELECT scriptname, applied FROM app.migrationsjournal ORDER BY scriptname;')" = "$HISTORICO_DEPOIS"
)
```

O roteiro reconstrói a projeção ao final. Para o grupo em teste, devem permanecer três registros pagos, seis eventos de cobrança e três recibos de ativação. Compare os três prazos. O primeiro nasce na compra. O segundo se soma ao primeiro. O terceiro começa após a pausa, no dia em que o pagamento tardio foi confirmado.

## Exercício 3 · Teste os limites de vigência em Release

Com a prova de renovação concluída, volte ao relógio normal antes de experimentar a API por conta própria. Os fatos já gravados mantêm as datas do ensaio.

```bash
export COMPOSE_FILE=compose.yaml
unset MYMEETINGS_BUSINESS_CLOCK_OFFSET_DAYS
docker compose up -d --no-deps --force-recreate api
```

Os testes fixam instantes antes, no ponto exato e depois do vencimento. O exercício Docker verifica o efeito do relógio sobre a API e o PostgreSQL.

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

Espere 49 testes nas três suítes. No [próximo capítulo](18%20-%20Formalize%20o%20contrato%20HTTP%20com%20OpenAPI.md), vamos formalizar o contrato HTTP do MyMeetings com OpenAPI e preparar operações de cadastro, propostas e grupos para o cliente web.
