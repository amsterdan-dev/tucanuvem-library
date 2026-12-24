# 15. Da cobrança à assinatura ativa

Lia pagou a assinatura do grupo. O comprovante está na tela, mas o site ainda não a deixa agendar o primeiro encontro. Ela deve pagar de novo?

## Mapa do capítulo

- Ler o quadro de Event Storming de Payments e separar cobrança, pagamento e habilitação.
- Modelar a cobrança inicial em centavos e reconstruir seu estado a partir dos eventos.
- Confirmar uma cobrança no simulador e gravar o evento de integração na outbox.
- Habilitar o grupo em Meetings por meio de uma inbox e controlar novos agendamentos.
- Testar no Docker a confirmação repetida e a reentrega entre módulos.

## Lia tem um grupo aprovado e precisa da assinatura

No [capítulo 14](14%20-%20Cancele%20inscri%C3%A7%C3%B5es%20e%20promova%20a%20lista%20de%20espera.md), o grupo já tinha agenda, inscrições e lista de espera. Agora uma aprovação continua dando ao grupo um lugar no catálogo. Para organizar **novos** encontros, o titular precisa de uma assinatura ativa. O catálogo e os encontros anteriores continuam acessíveis. Nesse desenho, aprovar a proposta, confirmar dinheiro recebido e habilitar uma ação são decisões com responsáveis diferentes.

![Quadro original de Event Storming de Payments. As áreas do quadro representam cobranças, pagamentos, assinaturas e as reações de outros módulos.](imagens/event-storming-payments-alta-resolucao.jpg)

*Figura 1. Quadro de Event Storming de Payments. Kamil Grzybek, licença MIT.*

Procure no quadro o pedido de compra de uma assinatura, a confirmação do pagamento e o efeito da assinatura sobre Meetings. O autor trata a cobrança da assinatura, as taxas de encontros e a renovação em fluxos próprios. Nesta etapa vamos implementar uma primeira cobrança de assinatura por grupo, com um preço fixo de R$ 49,90 e validade de 30 dias a partir da confirmação. O operador do laboratório representa o provedor de pagamento. [Event Storming do projeto original](https://github.com/kgrzybek/modular-monolith-with-ddd/blob/91c8ef24b4cb6ef558c95d8267fa07d68c7059f8/README.md#23-event-storming) · [Implementação original de Payments](https://github.com/kgrzybek/modular-monolith-with-ddd/tree/91c8ef24b4cb6ef558c95d8267fa07d68c7059f8/src/Modules/Payments)

## Três perguntas para abrir o anexo

Primeiro use estas perguntas para prever os resultados no papel. Deixe a pasta com os arquivos do capítulo 14 até preparar os dados no exercício 1. Depois de aplicar o anexo, acompanhe os três passos em `scripts/check-subscription-payments.py` durante o exercício 2.

Comece com duas colunas na sua ficha. À esquerda anote o que Lia já pagou. À direita, até quando o grupo pode agendar. Se você usar uma coluna só, não vai conseguir representar a situação que abriu o capítulo.

1. **Existe uma cobrança?** Faça o primeiro pedido e anote o identificador da cobrança. Repita para o mesmo grupo. Compare o `201` inicial ao `200` da repetição e confira o ID. Ainda falta a confirmação do pagamento.
2. **O dinheiro foi reconhecido?** Use o simulador. Localize o fato de confirmação em `payments.subscription_events` e a data de validade decidida. Mantenha a entrega interrompida no ponto indicado pelo ensaio. A confirmação pode existir antes de o grupo ter permissão para agendar.
3. **O grupo pode marcar a conversa?** Volte a entregar o aviso. Consulte a assinatura em Meetings e repita o agendamento com um horário permitido, na conta de Lia. A agenda responde à segunda coluna. Uma nova cobrança acrescentaria outro problema e não entregaria a mensagem pendente.

Leia o código nessa ordem. Comece pelo pedido da cobrança. Em seguida veja como Payments toma uma decisão a partir do histórico. Deixe a recepção em Meetings para quando já souber qual validade deve chegar. O anexo fornece a montagem e as migrations. Escreva a sua previsão antes de ler as verificações em `scripts/check-subscription-payments.py`.

![A cobrança começa pendente. Após o pagamento, a agenda ainda depende de receber a ativação e conferir o prazo.](imagens/percurso-15.png)

*Encontros · Tucanuvem. Três perguntas para abrir o anexo*

## 1. Separe a cobrança da confirmação

`PUT /api/payments/groups/{groupId}/subscription-charge` cria a primeira cobrança. O servidor usa a sessão para identificar o titular. Antes de pedir a cobrança a Payments, o host consulta a fachada de Meetings para verificar a autoria do grupo. Uma cobrança pendente tem ID, grupo, moeda e preço, mas ainda não tem horário de pagamento nem prazo de validade. O cliente envia o ID do grupo. O preço vem de Payments e fica registrado como `4990` centavos e `BRL`. Isso permite reproduzir o preço daquela cobrança mesmo se o preço do plano mudar. Pode-se apresentar `R$ 49,90` na interface sem usar ponto flutuante para persistir o valor.

Repetir o `PUT` para o mesmo grupo retorna a primeira cobrança. O identificador do grupo tem uma restrição `UNIQUE` na tabela de streams. Se dois `PUT` chegarem juntos, só um cria o stream. A outra transação localiza o stream já gravado com uma nova consulta. A criação do stream e a gravação do primeiro evento pertencem ao mesmo commit. [INSERT e ON CONFLICT no PostgreSQL 18](https://www.postgresql.org/docs/18/sql-insert.html#SQL-ON-CONFLICT)

| Operação | Resultado |
| --- | --- |
| `PUT /api/payments/groups/{groupId}/subscription-charge` | `201` para a primeira cobrança e `200` para a cobrança que já existe. |
| `GET /api/payments/groups/{groupId}/subscription-charge` | O titular vê `pending` ou `paid`. Recebe `404` se o grupo não lhe pertence ou ainda não tem cobrança. |
| `GET /api/meetings/meetingGroups/{groupId}/subscription` | O titular vê `active` e `validUntil` conforme o estado que Meetings já recebeu. |
| `POST /api/meetings/meetingGroups/{groupId}/meetings` | O organizador recebe `409` se a assinatura estiver ausente ou expirada. Com a assinatura ativa e os dados válidos, recebe `201`. |

## 2. Reconstrua o estado pelo stream

O agregado `SubscriptionPayment` representa a cobrança inicial. Cada linha do stream guarda um tipo de evento, sua versão e o payload. A primeira linha guarda `SubscriptionCharged`. A segunda, quando existe, guarda `SubscriptionPaymentConfirmed`. O adaptador carrega as linhas com `ORDER BY version` e chama `SubscriptionPayment.Replay`. O `GET` e o comando de confirmação usam esse mesmo estado reconstituído. [Event Sourcing no projeto original](https://github.com/kgrzybek/modular-monolith-with-ddd/blob/91c8ef24b4cb6ef558c95d8267fa07d68c7059f8/README.md#315-event-sourcing)

A tabela de streams identifica a cobrança e seu titular. O estado `pending` ou `paid` vem dos eventos. Essa diferença caracteriza Event Sourcing. Se o evento fosse apenas um registro de auditoria ao lado de uma coluna `paid` que governa o negócio, apagar a coluna impediria o sistema de decidir. Aqui o código lê o histórico para decidir. O laboratório aceita duas formas de histórico e recusa uma sequência inválida, como uma confirmação sem a cobrança.

```csharp
public static SubscriptionPayment Replay(IReadOnlyList<ISubscriptionPaymentEvent> history) => history switch
{
    [SubscriptionCharged charge] => new(charge, null),
    [SubscriptionCharged charge, SubscriptionPaymentConfirmed confirmation] => new(charge, confirmation),
    _ => throw new InvalidOperationException("Sequência inválida no stream da cobrança."),
};
```

O adaptador grava `version = 1` ao criar a cobrança e `version = 2` ao confirmar. `(charge_id, version)` identifica cada posição do stream. Para confirmar, `SELECT ... FOR UPDATE` bloqueia a linha de metadados da cobrança. Duas confirmações concorrentes para a mesma cobrança decidem em ordem. Depois de adquirir o bloqueio, a segunda lê o histórico de novo e encontra o evento que a primeira confirmou. Neste capítulo cada cobrança aceita uma única confirmação. Renovar será uma operação própria. [Bloqueios de linha no PostgreSQL 18](https://www.postgresql.org/docs/18/explicit-locking.html#LOCKING-ROWS) · [Read Committed no PostgreSQL 18](https://www.postgresql.org/docs/18/transaction-iso.html#XACT-READ-COMMITTED)

## 3. Confirme no simulador e habilite em Meetings

O comando de laboratório `confirm-subscription-payment` roda dentro do container da API e recebe o ID da cobrança e um UUID que representa a referência de confirmação. As rotas HTTP permitem criar e consultar a cobrança. O operador com acesso ao Docker é quem simula o recebimento. O teste usa referências e valores fictícios. Num fluxo com um provedor, o componente que confirma precisaria validar a origem e o valor recebido antes de emitir esse comando.

Na primeira confirmação, Payments grava três coisas na mesma transação. A referência de confirmação vai para `confirmation_receipts`, o fato `SubscriptionPaymentConfirmed` entra no stream e `GroupSubscriptionActivated` entra na outbox. Repetir a mesma referência na mesma cobrança resulta em `AlreadyConfirmed`, preservando os horários. Tentar usar outra referência naquela cobrança ou reutilizar a mesma referência para outra cobrança resulta em `Conflict`.

O worker lê a outbox e entrega uma mensagem com o ID do grupo, da cobrança e a validade. Meetings grava o recibo e a data em `group_subscriptions` na mesma transação. Novos agendamentos consultam essa data em Meetings. A data final é um limite exclusivo. No instante `validUntil` o grupo já precisa renovar para fazer um novo agendamento. A confirmação da outbox vem depois do commit em Meetings. Se a entrega for repetida nesse intervalo, as chaves únicas da inbox reconhecem a mesma ativação. [Integração entre módulos no projeto original](https://github.com/kgrzybek/modular-monolith-with-ddd/blob/91c8ef24b4cb6ef558c95d8267fa07d68c7059f8/README.md#37-modules-integration)

Um resultado `paid` em Payments pode coexistir por alguns instantes com `active: false` em Meetings. Isso aparece no exercício quando a entrega é pausada. O prazo já foi calculado e preservado no evento. A reentrega transporta o mesmo prazo, mesmo após recriar a API.

## Exercício 1 · Preserve a agenda e as inscrições anteriores

Continue na pasta `mymeetings-livro` com os arquivos do capítulo 14. Use os quatro blocos no mesmo terminal Bash, com Docker com Compose. O nome inclui o prefixo que os roteiros verificam. O primeiro bloco sobe um projeto Compose descartável na etapa anterior e cria uma inscrição confirmada para comparar depois da migration. Para deixar também um encontro sem inscrições, o `INSERT` prepara uma segunda linha de teste diretamente no banco descartável. O dia diferente a separa do encontro original. Confira a agenda inteira por ID, inclusive horários e título.

```bash
COMPOSE_PROJECT_NAME="mymeetings-cap10-ensaio-cap11-cap12-cap13-cap14-cap15-$(./m hex 5)" || exit 1
export COMPOSE_PROJECT_NAME
export COMPOSE_FILE=compose.yaml
export MYMEETINGS_HTTP_PORT=0
export MYMEETINGS_MAIL_PORT=0
export MYMEETINGS_WORKER_MODE=all
export MYMEETINGS_SUBSCRIPTION_WORKER_MODE=all

docker compose up -d --build
./m lab scripts/check-meeting-registrations.py

query_db() {
  docker compose exec -T postgres sh -ec '
    exec psql -X -v ON_ERROR_STOP=1 -At -U "$POSTGRES_USER" -d "$POSTGRES_DB" "$@"
  ' psql "$@"
}

query_db -c "
  INSERT INTO meetings.meetings
    (id, group_id, organizer_id, title, starts_at, ends_at, capacity)
  SELECT gen_random_uuid(), group_id, organizer_id, 'Encontro sem inscrições',
         starts_at + interval '1 day', ends_at + interval '1 day', capacity
  FROM meetings.meetings ORDER BY id LIMIT 1;"
agenda() {
  query_db -c 'SELECT id, group_id, organizer_id, title, starts_at, ends_at, capacity
               FROM meetings.meetings ORDER BY id;'
}
AGENDA_ANTES="$(agenda)"
BANCO="$(docker compose ps -q postgres)"
INSCRICOES_ANTES="$(query_db -c 'SELECT meeting_id, member_id, registered_at FROM meetings.meeting_registrations ORDER BY meeting_id, member_id;')"
HISTORICO_ANTES="$(query_db -c 'SELECT scriptname, applied FROM app.migrationsjournal ORDER BY scriptname;')"
(
  set -e
  trap 'echo "Confira o banco e o histórico de migrações." >&2' ERR
  test -n "$BANCO"
  test -n "$INSCRICOES_ANTES"
  test -n "$AGENDA_ANTES"
  test "$(query_db -c 'SELECT count(*) FROM meetings.meetings m
    WHERE NOT EXISTS (SELECT 1 FROM meetings.meeting_registrations r WHERE r.meeting_id = m.id);')" = 1
  test "$(printf '%s\n' "$HISTORICO_ANTES" | wc -l | tr -d '[:space:]')" = 8
)
```

Antes de extrair, anote o que deveria mudar na agenda de um grupo ao pedir a primeira cobrança, sem pagá-la. Separe a existência da dívida da permissão de agendar.

Baixe o [anexo incremental do capítulo 15](arquivos/mymeetings-capitulo-15-assinaturas.tar.gz) ao lado de `MyMeetings.slnx`. O anexo cria os projetos de Payments para domínio, aplicação, infraestrutura e eventos de integração, estende Meetings e aplica a migration `009_create_subscription_payments.sql`. Os novos ensaios de agendamento, inscrições e fila passam a ativar a assinatura do grupo antes de agendar.

```bash
./m tar -tzf mymeetings-capitulo-15-assinaturas.tar.gz
./m tar -xzf mymeetings-capitulo-15-assinaturas.tar.gz

docker compose stop api
docker compose up -d --build
HISTORICO_DEPOIS="$(query_db -c 'SELECT scriptname, applied FROM app.migrationsjournal ORDER BY scriptname;')"
(
  set -e
  trap 'echo "Confira o banco e o histórico de migrações." >&2' ERR
  test "$(docker compose ps -q postgres)" = "$BANCO"
  test "$(agenda)" = "$AGENDA_ANTES"
  test "$(query_db -c 'SELECT meeting_id, member_id, registered_at FROM meetings.meeting_registrations ORDER BY meeting_id, member_id;')" = "$INSCRICOES_ANTES"
  test "$(query_db -c 'SELECT count(*) FROM payments.subscription_events;')" = 0
  test "$(printf '%s\n' "$HISTORICO_DEPOIS" | head -n 8)" = "$HISTORICO_ANTES"
  test "$(printf '%s\n' "$HISTORICO_DEPOIS" | wc -l | tr -d '[:space:]')" = 9
  printf '%s\n' "$HISTORICO_DEPOIS"
)
```

## Exercício 2 · Observe a diferença entre pago e ativo

O roteiro usa contas confirmadas pelo Mailpit. Ele aprova dois grupos, cria cobranças, verifica as permissões e tenta agendar sem assinatura. O simulador confirma uma cobrança duas vezes com a mesma referência. O teste também tenta uma referência diferente para a mesma cobrança e tenta reaproveitar a referência para o segundo grupo. Os dois casos retornam conflito. Observe as versões do stream em PostgreSQL e o grupo ainda bloqueado enquanto a entrega está pausada.

```bash
./m lab scripts/check-subscription-payments.py
query_db -c 'SELECT charge_id, version, kind FROM payments.subscription_events ORDER BY charge_id, version;'
docker compose run --rm --no-deps migrator
(
  set -e
  trap 'echo "Confira o banco e o histórico de migrações." >&2' ERR
  test "$(query_db -c 'SELECT scriptname, applied FROM app.migrationsjournal ORDER BY scriptname;')" = "$HISTORICO_DEPOIS"
)
```

A primeira entrega grava o prazo em Meetings, libera o agendamento e deixa a outbox pendente no modo `before-ack`. Com a API recriada no modo normal, a segunda entrega retorna `False` no log e confirma a outbox. O roteiro exige um recibo, a mesma validade e apenas dois eventos no stream pago. A outra cobrança continua pendente e o segundo grupo continua sem assinatura ativa.

## Exercício 3 · Teste o replay e o limite do prazo em Release

O SDK do Docker executa os testes de Payments e Meetings. Procure o teste que reconstrói uma cobrança paga e o caso em que `now` é exatamente igual a `validUntil`.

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

Espere cinco testes de domínio de Payments, 37 de domínio de Meetings e três de infraestrutura. No [próximo capítulo](16%20-%20Projete%20e%20reconstrua%20a%20consulta%20de%20cobran%C3%A7as.md), vamos criar uma projeção de cobranças e reconstruí-la a partir dos eventos gravados.
