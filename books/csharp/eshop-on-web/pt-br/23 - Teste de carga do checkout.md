# 23. Meça o checkout sob concorrência

## Mapa do capítulo

- Transformar uma pergunta de capacidade em um cenário de carga com critérios verificáveis.
- Preparar contas por usuário virtual e medir o fluxo de checkout e cancelamento.
- Interpretar os thresholds do k6 ao lado de traces e métricas do Grafana.
- Conferir se o saldo volta ao valor inicial após todos os pedidos de teste.

## Defina o cenário antes de coletar números

A loja pode aprovar um pedido num teste E2E e ainda ficar lenta quando várias pessoas tentam reservar o mesmo produto. O checkout disputa linhas do banco para manter o saldo correto. Para medir esse efeito, vamos simular cinco pessoas comprando o mesmo produto. Cada uma faz quatro rodadas. Em cada rodada consulta o catálogo, coloca uma unidade no carrinho, lê o resumo, cria um pedido com os itens confirmados e cancela para devolver a unidade. Cinco **usuários virtuais** mantêm cookies separados. A mesma pessoa repete o fluxo com a própria sessão e uma chave de idempotência nova a cada checkout.

É um cenário pequeno, com quantidade conhecida de operações. O executor `per-vu-iterations` fixa as quatro rodadas por usuário. Uma rodada só termina quando recebe todas as respostas, portanto lentidão no sistema diminui o ritmo com que cada usuário faz novos pedidos. Para estudar uma taxa de entrada que deve permanecer constante durante a lentidão, procure os executores de taxa de chegada do k6. Escolha o modelo de acordo com a carga que quer representar. [Executores do k6](https://grafana.com/docs/k6/latest/using-k6/scenarios/executors/)

## Prepare o teste sem medir o cadastro como checkout

Aplique o [anexo do capítulo 23](arquivos/eshop-capitulo-23.tar.gz) na raiz da loja. Ele acrescenta o perfil `load` do Compose e `tests/load/checkout.js`.

```bash
archive="$HOME/Downloads/eshop-capitulo-23.tar.gz"
./m listar "$archive"
./m aplicar "$archive"
```

O `setup` escolhe um produto com pelo menos cinco unidades e cria contas confirmadas pelo Mailpit. O k6 passa os e-mails e o ID do produto aos usuários virtuais. Cada um faz login no primeiro ciclo e guarda seus cookies para os ciclos seguintes. As operações de escrita buscam um token antiforgery, enviam `X-CSRF` e informam a mesma origem usada na requisição. O k6 chama o storefront pela rede Docker e o storefront repassa a mutação ao backend. Assim o teste passa pela fronteira de sessão e pelo mesmo relay que a página usa.

Os tags `phase` e `operation` separam cadastro, carregamento de token, checkout e cancelamento. O k6 mede a duração da chamada HTTP de checkout no cliente. O histograma do capítulo 22 mede o trecho de checkout dentro da API. O primeiro valor inclui mais trabalho, entre ele o relay e a resposta pela rede Docker. O tempo de buscar o token aparece em outra operação do k6.

```javascript
thresholds: {
  checks: ['rate==1'],
  'http_req_failed{phase:load}': ['rate<0.01'],
  'http_req_duration{operation:checkout}': ['p(95)<1000'],
  'http_reqs{operation:checkout}': [`count==${users * iterations}`],
},
```

O cenário precisa realizar vinte checkouts, passar em todos os checks, ficar abaixo de 1% de erros HTTP na fase de carga e ter p95 do checkout abaixo de 1.000 ms. Esses valores são critérios do laboratório. O ambiente, o perfil de acesso e o objetivo do produto entram na decisão sobre metas de uma loja real. Um `check` registra o que uma resposta fez. Um **threshold** usa métricas acumuladas para decidir o código de saída da execução. O último check roda no `teardown` e compara o saldo final com a leitura anterior à carga. [Thresholds do k6](https://grafana.com/docs/k6/latest/using-k6/thresholds/)

Na aplicação de referência, uma rodada com outras compilações em andamento passou nas 187 verificações, mas o p95 da compra ficou em 1,42 segundo. Com menos trabalho concorrente, repetimos a mesma carga no mesmo computador. As 187 verificações passaram de novo e o p95 caiu para 376 ms. A primeira rodada falhou no critério de duração. A segunda passou. O limite continuou em um segundo.

O que podemos concluir? O comportamento exigido apareceu nas duas amostras. A experiência de espera foi diferente. Antes de mexer no código da compra, registre o que mais disputava o computador e repita a medição. Vinte pedidos são poucos para atribuir a diferença a uma causa específica. Para investigar, mantenha uma variável de cada vez sob controle e compare várias rodadas com os registros do servidor.

### Vinte respostas podem esconder cinco compras

Imagine que a loja guarde o primeiro pedido de cada comprador e o devolva nas quatro rodadas. Cancelar outra vez um pedido já cancelado pode responder com sucesso. O estoque volta ao valor inicial. O contador chega a vinte. Quantos pedidos novos você consegue encontrar?

É por isso que cada comprador mantém um conjunto de identificadores. Em cada rodada, exija um identificador novo, estado `AwaitingPayment` e uma unidade do produto escolhido. Confira a identidade de novo ao cancelar. No fim da quarta rodada, a conta criada só para este ensaio precisa listar os mesmos quatro pedidos distintos, todos cancelados. Compare esse histórico com as vinte chamadas e com o estoque final. Cada evidência testa uma propriedade diferente.

## Exercícios

### 1. Execute a carga e confira o invariante

Use a loja de desenvolvimento do exercício anterior, com produtos de demonstração e Mailpit. Se ela estiver parada, execute `bash scripts/setup-local.sh --observability`. Aguarde o catálogo e o Mailpit responderem antes de iniciar.

```bash
./m curl -fsS --retry 30 --retry-all-errors --retry-delay 2 \
  "http://127.0.0.1:${ESHOP_WEB_PORT:-5115}/api/catalog" -o /dev/null
./m curl -fsS --retry 30 --retry-all-errors --retry-delay 2 \
  "http://127.0.0.1:${ESHOP_MAIL_PORT:-8026}/livez" -o /dev/null

docker compose -f compose.yaml -f compose.observability.yaml -f compose.load.yaml \
  run --rm --no-deps k6
```

Confira vinte checkouts, o resultado dos thresholds e a linha de comparação do saldo. O banco guarda as contas e pedidos sintéticos, e todas as reservas do cenário aprovado terminam canceladas. Use somente seu laboratório para que uma compra de outra pessoa não altere o saldo esperado pelo teste.

### 2. Investigue a janela no Grafana

Na mesma janela da carga, leia a taxa por `outcome` e examine o p95. Se a janela passou rápido, use o seletor de intervalo para abranger a execução. Consulte um trace recente para ver a proporção aproximada entre checkout e reserva. Compare o p95 do k6, medido no cliente e sobre esse conjunto de requisições, com o do Prometheus, estimado pelas faixas do histograma e pelo intervalo de consulta. Registre também quantos checkouts ocorreram, para preservar o contexto do número.

### 3. Explique o próximo experimento

Imagine que a linha de checkout indique p95 de 990 ms e o limite seja 1.000 ms. A execução passou. Com vinte compras, poucas observações têm muito peso nessa ponta da distribuição. Anote o saldo antes e depois, quantas compras foram aceitas e quantas reservas foram devolvidas. Repita com os mesmos recursos e sem outra compilação concorrendo pela máquina. Se a próxima rodada cruzar o limite, investigue a variação antes de anunciar quantos clientes a loja suporta.

Se as requisições ficaram mais lentas sem erro de saldo, escreva uma hipótese que possa medir. Compare, por exemplo, cinco usuários disputando o mesmo item com cinco distribuídos entre itens, mantendo o resto igual. Pense separadamente no que mede desempenho, no que mede correção e no que precisa de mais observações para investigar o gargalo. Anote também quais recursos a máquina disponibilizou e qual cenário executou.

## Confira e guarde

Guarde o comando, a configuração, o relatório do k6 e o horário da coleta. Ao terminar, pare o ambiente local com o mesmo conjunto de arquivos Compose. O próximo capítulo vai criar uma segunda pilha e exercitar um deploy por HTTPS.

```bash
docker compose -f compose.yaml -f compose.observability.yaml -f compose.load.yaml down
```

[Voltar ao capítulo 22](22%20-%20Traces%20e%20metricas%20no%20Grafana.md) · [Sumário](Sum%C3%A1rio.md) · [Ir ao capítulo 24](24%20-%20Staging%20com%20Docker%20e%20HTTPS.md)
