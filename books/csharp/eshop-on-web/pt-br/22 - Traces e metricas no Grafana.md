# 22. Siga o checkout com traces e métricas no Grafana

## Mapa do capítulo

- Usar um trace para investigar uma compra e métricas para acompanhar o comportamento de muitas compras.
- Instrumentar a API e a reserva com OpenTelemetry sem levar dependências de observabilidade para o domínio.
- Conectar a API ao Collector, ao Tempo e ao Prometheus e consultar os dados pelo Grafana.
- Criar e cancelar um pedido de teste e conferir o caminho completo da telemetria.

## De um pedido à saúde da loja

Uma cliente diz que o checkout demorou. Para investigar aquela compra, precisamos seguir o pedido pelo código e ver onde o tempo foi gasto. Um **trace** agrupa intervalos de trabalho chamados **spans**. Cada span tem começo, fim e, quando há um pai, a relação com outro span. O ASP.NET Core abre o span da requisição HTTP. Dentro dele registramos `checkout` e, dentro do caso de uso, `stock.reserve` para cada item cuja reserva é tentada. Se a compra tem dois produtos, podemos ver duas operações de reserva com o mesmo pai.

Para saber quantas compras foram aceitas por segundo ou se a demora afeta muita gente, usamos **métricas**. Um contador acumula eventos. Um histograma acumula observações em faixas de valores, e o Prometheus usa essas faixas para estimar percentis. Se o p95 estimado for 300 ms num intervalo, aproximadamente 95% das observações desse intervalo ficaram até aquele valor. O p95 pode subir enquanto a média continua parecida, por exemplo quando uma parte dos pedidos passa mais tempo esperando por estoque.

## Instrumente as fronteiras

Parta da loja do capítulo 21. Baixe o [anexo do capítulo 22](arquivos/eshop-capitulo-22.tar.gz) e extraia na raiz da loja. Ele traz as dependências com os arquivos de lock, a instrumentação, a configuração dos serviços e o teste de observabilidade.

```bash
archive="$HOME/Downloads/eshop-capitulo-22.tar.gz"
./m listar "$archive"
./m aplicar "$archive"
```

A instrumentação fica no projeto `Shop.Api`. O registro do OpenTelemetry em `Program.cs` escuta o ASP.NET Core, as métricas do runtime e os instrumentos próprios da loja. O repositório de checkout é a adaptação para EF Core, por isso ele consegue cronometrar o trabalho de estoque sem colocar um SDK no caso de uso ou na entidade. `ActivitySource` cria spans que acompanham o contexto atual, inclusive através de `await`. O `using` fecha o span quando a operação termina, inclusive se ela lançar uma exceção. A atividade pode ser nula quando ninguém está inscrito naquela fonte.

```csharp
internal static readonly ActivitySource Activities = new("Shop.Ordering");
private static readonly Meter Meter = new("Shop");
internal static readonly Counter<long> Checkouts =
    Meter.CreateCounter<long>("shop.checkout.requests");
internal static readonly Histogram<double> CheckoutDuration =
    Meter.CreateHistogram<double>("shop.checkout.duration", "s");
```

No endpoint, um `finally` registra duração e resultado uma única vez por execução, com os valores `accepted`, `rejected`, `conflict` ou `error`. Aqui contamos tentativas que chegaram ao endpoint, inclusive uma repetição idempotente aceita. Uma solicitação com resumo antigo conta como `conflict` e só chega ao trecho de reserva na nova confirmação. Para contar pedidos únicos seria preciso usar o evento de criação do pedido. O worker da outbox mede `sent`, `retry` e `lease_lost` em outro contador. Uma tentativa de reenvio pode acontecer minutos depois da compra e tem seu próprio ciclo.

Quando o cliente já traz um contexto W3C em `traceparent` e `tracestate`, o relay repassa esses headers para a API. Assim a API pode continuar o trace do chamador. O laboratório instrumenta os spans do backend. O teste gera o cabeçalho com um identificador novo para encontrar a compra exata que acabou de fazer. Tags como `outcome` têm um conjunto fixo de valores. Usar e-mail, ID do pedido ou caminho bruto como label criaria séries em excesso e poderia expor dados. O Collector também remove atributos de URL que podem carregar tokens em query strings. Ao acrescentar novos instrumentos, avalie os campos que passam por eles. [Instrumentação .NET com OpenTelemetry](https://opentelemetry.io/docs/languages/dotnet/instrumentation/) · [W3C Trace Context](https://www.w3.org/TR/trace-context/)

Para o contador de recibos, volte à disputa do capítulo 20. Uma falha de SMTP tardia que já não pode gravar a próxima tentativa entra em `lease_lost`. Só conte `retry` quando a linha realmente mudou. Se o painel subir em `lease_lost`, verifique a duração dos envios e da autorização antes de culpar a caixa de correio do cliente.

## Passe do processo ao painel

| Componente | O que faz com o sinal |
| --- | --- |
| OpenTelemetry .NET | Coleta e exporta traces e métricas por OTLP gRPC dentro da rede Compose. |
| Collector | Recebe os sinais, limita memória, remove atributos de URL dos traces e agrupa os envios na fila do exportador para o Tempo. Expõe as métricas em `:9464` para scrape. |
| Tempo | Guarda spans e permite procurar traces por identificador ou por uma expressão TraceQL. |
| Prometheus | Lê os contadores e histogramas do Collector em intervalos regulares e guarda amostras com timestamp. |
| Grafana | Consulta as duas fontes configuradas por arquivo. O dashboard mostra séries do checkout e a página Explore permite investigar o trace. |

O overlay `compose.observability.yaml` define `OTEL_EXPORTER_OTLP_ENDPOINT` para a API e inicia as ferramentas. O Collector recebe métricas a cada cinco segundos neste laboratório. A exportação e o scrape ocorrem em etapas, então algumas amostras aparecem depois da resposta HTTP. Os traces ficam no armazenamento temporário do Tempo. O Prometheus usa um volume para sua série histórica. As portas de consulta foram publicadas em loopback e o Grafana local concede leitura anônima ao visitante daquele ambiente. [Batching no Collector](https://opentelemetry.io/blog/2026/collector-batching-migration/) · [Tempo HTTP API](https://grafana.com/docs/tempo/latest/api_docs/) · [Prometheus HTTP API](https://prometheus.io/docs/prometheus/latest/querying/api/)

## Exercícios

### 1. Encontre uma compra de ponta a ponta

Na raiz da loja, rode o setup com o overlay e instale as dependências de teste com o `./m npm ci` do capítulo 6.

```bash
bash scripts/setup-local.sh --observability
./m npm ci
./m curl -fsS --retry 30 --retry-all-errors --retry-delay 2 \
  "http://127.0.0.1:${ESHOP_WEB_PORT:-5115}/" -o .local/home-observabilidade.html
./m curl -fsS --retry 30 --retry-all-errors --retry-delay 2 \
  "http://127.0.0.1:${ESHOP_GRAFANA_PORT:-3035}/api/dashboards/uid/eshop-checkout" -o /dev/null
```

Abra `http://127.0.0.1:3035` e acesse **Explore**. Faça uma busca antes de comprar e guarde a janela de tempo. Depois da compra, registre o horário e o identificador. Se a busca continuar vazia, separe três possibilidades. O Prometheus pode ainda não ter feito outra coleta. O Tempo pode ainda estar recebendo os dados. Ou o filtro pode apontar para outro serviço ou intervalo. Amplie a janela e procure o identificador exato antes de repetir a compra. Encontrar o pedido no banco e não encontrar o rastreio aponta para uma investigação diferente de não encontrar o pedido.

Execute o teste para fazer a compra.

```bash
docker compose -f compose.yaml -f compose.observability.yaml -f compose.browser.yaml \
  run --rm --no-deps browser node node_modules/@playwright/test/cli.js \
  test chapter22.spec.ts
```

O teste cria uma conta confirmada via Mailpit, lê o carrinho para compor `confirmedItems`, reserva um produto, cancela o pedido e confere o saldo. Em seguida consulta Tempo e Prometheus pelas fontes do Grafana e imprime o ID do trace. Ele espera aparecerem o span HTTP, `checkout` e `stock.reserve`, além do contador e da contagem de durações do checkout.

O identificador liga o trace àquela compra. As consultas ao Prometheus verificam se existem séries com valores positivos. Uma compra anterior pode ter deixado esses valores. Para observar a variação, registre o total antes de repetir o teste, opere sem outros compradores e espere a coleta seguinte, como no exercício 2.

Abra [o dashboard da loja no Grafana local](http://127.0.0.1:3035/d/eshop-checkout) e selecione os últimos cinco minutos. Em **Explore**, escolha **Tempo**, selecione a consulta por **Trace ID** e cole o ID impresso. Expanda os spans e compare a duração da reserva com a duração do checkout. Se estiver usando outra porta, ajuste o endereço do painel. Um intervalo sem compras pode exibir zero ou perder a linha quando as séries deixam a janela.

### 2. Leia o contador antes de ler a taxa

No Explore, escolha **Prometheus** e consulte o total aceito. Repita o teste e compare o total, esperando o próximo scrape.

```promql
sum(shop_checkout_requests_total{outcome="accepted"})
```

Agora compare a taxa por resultado e o p95 do histograma. A soma preserva `le`, que identifica o limite de cada faixa. A configuração da API usa limites em segundos, com faixas menores perto de durações esperadas para o checkout, como 25, 50 e 100 ms. Faixas muito largas nessa região deixam o p95 estimado menos preciso. A janela de um minuto favorece a visualização de um laboratório curto. Em uma loja com pouco tráfego, use uma janela maior de acordo com a pergunta e a frequência de scrape.

```promql
sum by (outcome) (rate(shop_checkout_requests_total[1m]))
```

```promql
histogram_quantile(0.95, sum by (le) (rate(shop_checkout_duration_seconds_bucket[1m])))
```

### 3. Observe uma entrega da outbox

O primeiro exercício cancela o pedido. Para produzir um recibo, repita o teste de pagamento do capítulo 18. Ele usa uma conta de laboratório e o pagamento simulado. Confira depois o contador de entregas no Prometheus. No primeiro envio, a primeira amostra pode já trazer o valor `1`. Para ver a variação no painel, espere a série aparecer e gere outro recibo. Assim o Prometheus tem amostras antes e depois da nova entrega.

```bash
docker compose -f compose.yaml -f compose.observability.yaml -f compose.browser.yaml \
  run --rm --no-deps -e "LAB_OUTBOX_TAG=observacao-$(./m node -p "require('node:crypto').randomBytes(4).toString('hex')")" browser \
  node node_modules/@playwright/test/cli.js test chapter18.spec.ts
```

```promql
sum(shop_notice_deliveries_total{outcome="sent"})
```

### 4. Escolha o sinal para cada pergunta

Uma tentativa de compra recebeu conflito e outra ficou lenta. Procure a duração e o resultado de uma tentativa específica no trace. Use as métricas para descobrir se conflitos e latências parecidas aumentaram naquele intervalo. Para explicar o que mudou, combine as observações com o que você viu nos testes e nas alterações recentes da aplicação.

## Confira e guarde

A loja tem dois caminhos de observação independentes. O trace mostra as operações de uma tentativa e as métricas resumem séries ao longo do tempo. Mantenha os serviços de observabilidade em execução para o capítulo 23.

[Voltar ao capítulo 21](21%20-%20Testes%20de%20contrato%20OpenAPI.md) · [Sumário](Sum%C3%A1rio.md) · [Ir ao capítulo 23](23%20-%20Teste%20de%20carga%20do%20checkout.md)
