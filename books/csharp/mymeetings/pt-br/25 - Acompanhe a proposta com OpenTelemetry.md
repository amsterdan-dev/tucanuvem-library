# 25. Acompanhe a proposta com OpenTelemetry

## Mapa do capítulo

- Diferenciar o trace de uma operação, a correlação pelo ID da proposta e os contadores agregados.
- Instrumentar o envio, a entrada em Administration, a aprovação e a publicação em Meetings.
- Preservar o contexto de trace quando a mensagem passa pela outbox e pela inbox.
- Exportar traces para Tempo e métricas para Prometheus com o OpenTelemetry Collector.
- Validar os sinais no Grafana a partir de um cadastro, uma proposta e uma aprovação no Docker.

## Onde a proposta ficou esperando?

No [capítulo 24](24%20-%20Leve%20as%20verifica%C3%A7%C3%B5es%20para%20a%20CI.md), a CI verificou que uma proposta aprovada aparece no catálogo. Agora imagine que Lia vê **Em avaliação** por mais tempo que o esperado. A requisição de envio já respondeu. A proposta pode estar na outbox de Meetings, na inbox de Administration ou aguardando a decisão de uma pessoa. Esses pontos pedem investigações diferentes.

Um **span** registra uma operação com início, fim e atributos. Um **trace** reúne spans que compartilham um `traceId` e mostra como se relacionam. O nome do span diz o que aconteceu. O ID da proposta nos permite localizar aquele caso de negócio em traces diferentes. Uma **métrica** agrega muitas operações. Ela mostra, por exemplo, quantas aprovações foram registradas e quantos grupos chegaram ao catálogo. [Instrumentação OpenTelemetry em .NET](https://opentelemetry.io/docs/languages/dotnet/instrumentation/)

![Diagrama C4 desta edição com a API, o banco e os demais serviços do MyMeetings.](imagens/c4-containers-atual.png)

*Figura 1. Topologia que já usamos no laboratório, adaptada do C4 original de Kamil Grzybek. Nesta etapa, a API envia telemetria para uma pilha de observabilidade na rede do Docker.*

## 1. Separe a decisão humana das duas entregas

Enviar uma proposta e aprová-la são duas operações HTTP, em sessões distintas. Cada uma inicia seu próprio trace. O que liga essas operações é a proposta que ambas representam. Usamos `mymeetings.proposal.id` nos spans para achar os dois traces mesmo se a aprovação ocorrer muito depois do envio.

| Trace | Spans que vamos seguir |
| --- | --- |
| Envio da proposta | `meetings.propose` confirma a proposta com a outbox. `administration.receive-proposal` registra a chegada na inbox. `administration.open-review` abre a avaliação. |
| Aprovação da proposta | `administration.approve` registra a decisão. `meetings.apply-approval` aplica a decisão, registra o recibo e publica o grupo. |

Dentro de cada trace, a ligação entre spans tem outra função. Quando a requisição termina, `Activity.Current` daquela operação deixa de acompanhar o código que a originou. O worker lê a fila em outra execução. Para retomar o trace, os dois eventos carregam campos opcionais `TraceParent` e `TraceState` no JSON que já é gravado na outbox. Mensagens anteriores continuam legíveis com os campos ausentes. Esses campos registram contexto de transporte em vez de mudar as regras da proposta. [W3C Trace Context](https://www.w3.org/TR/trace-context/)

Em `PostgresProposalUnitOfWork.cs`, o contexto é copiado enquanto o span da proposta ainda está ativo.

```csharp
var message = new MeetingGroupProposed(
    Guid.NewGuid(), proposal.Id.Value, proposal.ProposedBy.Value,
    proposal.Name, proposal.Description, proposal.Location.City,
    proposal.Location.CountryCode, proposal.ProposedAt)
{
    TraceParent = Activity.Current?.Id,
    TraceState = Activity.Current?.TraceStateString,
};
```

O worker reconstrói o pai com `ActivityContext.TryParse` e inicia um span do tipo `Consumer`. Ao entregar a proposta para a inbox, grava o contexto desse novo span. Quando Administration processa a inbox, `administration.open-review` aparece abaixo de `administration.receive-proposal`. Na volta, `meetings.apply-approval` fica abaixo de `administration.approve`. O mesmo processo ASP.NET Core hospeda esses módulos. A mudança observada na estrutura do trace vem da fronteira assíncrona, mesmo em um monólito.

O ID da mensagem continua sendo usado para idempotência. O contexto de trace ajuda a investigar uma reentrega. É a chave da inbox que impede repetir o efeito da mensagem.

## 2. Conte as transições confirmadas

O `Meter` da API registra o contador `mymeetings.proposal.transitions` com um único atributo de negócio, `transition`. O exportador do Collector torna o contador consultável como `mymeetings_proposal_transitions_total` no Prometheus.

| Rótulo | Quando o contador avança |
| --- | --- |
| `submitted` | A fachada de Meetings retorna depois de confirmar a proposta. |
| `approved` | Administration confirma uma decisão nova e sua mensagem de aprovação. |
| `published` | Meetings confirma a aplicação da mensagem e a criação do grupo. |

O worker só conta `published` quando `PostgresApprovalInbox.ApplyAsync` retorna `true`. Receber de novo uma aprovação que já foi aplicada retorna `false`. Isso evita contar a reentrega como um segundo grupo publicado.

Um ID diferente por proposta criaria uma série nova para cada caso. Por isso o ID fica nos spans. Nas métricas, os três valores fixos de `transition` bastam para comparar volumes. Os contadores medem o tráfego observado durante a execução e podem reiniciar com o processo. Para consultar o estado atual do catálogo, use os dados de Meetings.

O painel também usa as métricas HTTP coletadas pela instrumentação do ASP.NET Core. A taxa mostra requisições por segundo. O p95 estima o limite abaixo do qual ficaram aproximadamente 95% das durações HTTP na janela consultada. Uma resposta HTTP rápida ao enviar a proposta ainda pode ser seguida de uma longa espera até a aprovação.

## 3. Ligação entre a API e o painel

`compose.observability.yaml` habilita a instrumentação da API e define o destino OTLP. O Collector recebe os dois sinais por gRPC. Para traces, agrupa spans, remove atributos com URLs brutas e encaminha para Tempo. Para métricas, expõe um endpoint que o Prometheus consulta periodicamente. O Grafana tem uma fonte de dados para cada armazenamento e carrega o painel MyMeetings a partir de arquivos versionados em `ops/observability`. [Configuração do Collector](https://opentelemetry.io/docs/collector/configuration/) · [Provisionamento no Grafana](https://grafana.com/docs/grafana/latest/administration/provisioning/)

```text
API .NET ── OTLP/gRPC ──> Collector ── traces ──> Tempo <───── Grafana Explore
                             │
                         métricas expostas <── Prometheus <── painel MyMeetings
```

O Grafana deste laboratório fica no loopback, em `127.0.0.1`. Collector, Tempo e Prometheus se comunicam na rede interna do Compose. A instrumentação do fluxo registra o ID da proposta, o nome das operações e o resultado das etapas. O ensaio também confere a ausência do nome do grupo e dos e-mails nos traces. Esses dados continuam no aplicativo e ficam fora da telemetria do exercício.

## Exercício 1 · Rode o fluxo instrumentado em um ambiente descartável

Continue na raiz do laboratório do capítulo 24. Baixe o [anexo incremental do capítulo 25](arquivos/mymeetings-capitulo-25-opentelemetry-grafana.tar.gz) ao lado de `MyMeetings.slnx`.

```bash
tar -tzf mymeetings-capitulo-25-opentelemetry-grafana.tar.gz
tar -xzf mymeetings-capitulo-25-opentelemetry-grafana.tar.gz
make test-observability
```

O script usa Bash, Python 3, OpenSSL e Docker Compose. Ele prepara um banco novo, cadastra e confirma um membro, cria uma proposta, aprova com outra conta e espera o grupo aparecer no catálogo. Pelo Grafana, consulta Tempo e Prometheus e confere as relações entre spans e o avanço dos três contadores. Procure no log o ID da proposta e os dois IDs de trace. Ao terminar, o alvo remove os containers e volumes que usou no ensaio.

## Exercício 2 · Deixe o painel aberto e siga a proposta

Abra um terminal novo na raiz de `mymeetings-livro`. Com o `.env` do capítulo 1, suba o ambiente que permanece disponível enquanto você explora.

```bash
export COMPOSE_FILE=compose.yaml:compose.observability.yaml
docker compose up -d --build api collector tempo prometheus grafana
python3 scripts/check-observability.py
```

Abra [Grafana em localhost](http://127.0.0.1:3045/d/mymeetings-overview/mymeetings) e confira **Propostas enviadas**, **Propostas aprovadas** e **Grupos publicados**. Em **Explore**, escolha **Tempo**. Abra cada trace pelo ID impresso ou, no modo **TraceQL**, substitua o valor de exemplo pelo ID da proposta.

```traceql
{ span.mymeetings.proposal.id = "ID-DA-PROPOSTA" }
```

Procure primeiro a entrada da proposta na inbox e a abertura de sua avaliação. No outro trace, procure a aprovação e a publicação. Compare os tempos do span HTTP e do consumidor. O que demorou mais neste ensaio, a requisição ou a entrega ao worker? [Consultas de traces no Grafana](https://grafana.com/docs/grafana/latest/datasources/tempo/query-editor/)

## Exercício 3 · Compare a decisão e seu efeito

Em `ProposalDeliveryWorker.cs`, localize a condição que soma `published`. Em **Explore**, selecione **Prometheus** e consulte as três transições.

```promql
sum by (transition) (mymeetings_proposal_transitions_total)
```

Rode `python3 scripts/check-observability.py` novamente no mesmo ambiente. Compare as contagens antes e depois. Se o número de aprovações subisse e o de publicações ficasse no valor anterior, procure o trace de uma aprovação e confira se existe o span `meetings.apply-approval`. Isso ajuda a decidir se você deve verificar primeiro a decisão ou sua entrega a Meetings.

Feche o ambiente quando terminar.

```bash
docker compose down
unset COMPOSE_FILE
```

No [próximo capítulo](26%20-%20Fa%C3%A7a%20staging%20com%20HTTPS%20e%20restaure%20o%20PostgreSQL.md), vamos preparar o staging com HTTPS no Docker e testar o deploy, o rollback e a restauração do PostgreSQL.
