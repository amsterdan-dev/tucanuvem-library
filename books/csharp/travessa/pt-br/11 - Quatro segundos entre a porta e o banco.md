# 11. Quatro segundos entre a porta e o banco

A entrada recebeu uma chamada, o processo ASP.NET Core registrou espera e a equipe do banco não viu pico de CPU. Antes de acrescentar uma máquina, escolha uma requisição concreta e tente explicar **onde** ela gastou o tempo. O título do capítulo propõe um problema de quatro segundos. Usaremos uma espera menor para exercitar a investigação sem confundi-la com os prazos de desistência da aplicação.

## Histórias, medidas e intervalos

Um log é o relato de um evento. Uma métrica resume observações em série, por exemplo quantas respostas falharam. Um *trace* registra uma operação como árvore de intervalos, os *spans*. O identificador do trace relaciona os intervalos. Duas atividades de 300 ms em paralelo podem caber nos mesmos 300 ms. Somar todas as durações de uma árvore conta o mesmo tempo várias vezes.

![O identificador liga o pedido no HAProxy à API. A operação gera rastros e medidas para investigar a espera.](imagens/desenho-11.png)

A seta de métricas mostra a origem dos dados. Prometheus inicia a consulta. A API envia spans por OTLP, protocolo de telemetria do OpenTelemetry. O HAProxy registra a resposta `X-Pedido` recebida da API. Isso permite relacionar o salto do proxy, mas não cria um span de rede no HAProxy nem mede todo o caminho desde o navegador. O exercício rastreia a rota direta da API. Para SSR precisaríamos também instrumentar Node e propagar contexto nas requisições internas.

## Ligue a extensão por uma razão

O perfil essencial funciona sem a pilha de observação. Em máquinas com pouca memória siga só os logs, os contadores e a seção de conexões. Em A use `./m lab dc logs --tail 25 lb01 api01 api02` e `./m lab sql db02 < db/estado.sql`. Se tiver margem, depois do capítulo 10 ligue a extensão com a execução abaixo. Faça antes uma leitura de `docker stats --no-stream`.

```bash
(
  set -euo pipefail
  : "${LAB:?defina a bancada principal}"
  # A, após promover db02 e recuperar a entrada
  bash ops/observar
  ids=$(docker ps -q --filter "label=com.docker.compose.project=travessa-$LAB")
  test -n "$ids"
  docker stats --no-stream $ids
)
```

O comando `bash ops/observar` inicia Jaeger, Prometheus e Grafana. Se a seleção dos contêineres falhar ou vier vazia, o bloco para antes de pedir estatísticas. Sem os IDs, a medição incluiria outras aplicações. `OTEL_EXPORTER_OTLP_ENDPOINT` passa a apontar para `http://127.0.0.1:4317` e as APIs são recriadas. Essa é uma alteração de ambiente feita com uma pausa deliberada. `api/Program.cs` registra a instrumentação de ASP.NET Core, a fonte de atividades `Npgsql` e o exportador. `AddService` distingue app01 e app02. O cliente pede `/api/espera`, recolhe `X-Pedido` e aguarda a exportação. `ops/medir.mjs` busca pelo ID na API local do Jaeger e exige atividade com atributos de banco. O teste compara `X-No` com `X-Replica` e exige o mesmo `X-Pedido` no log do HAProxy e na linha de GET 200 da API indicada. Se um elo faltar, a prova para.

No exemplo medido, o ID ligou o pedido ao trace. O código da consulta ajuda a interpretar o tempo do banco.

| Evidência | Observação |
| --- | --- |
| HAProxy | app02, HTTP 200, total de 361 ms no log |
| Trace do ASP.NET Core | `GET /api/espera` com 359,766 ms |
| Span Npgsql | `postgresql` com 353,73 ms |
| Servidor SQL | O código executou `SELECT pg_sleep(0.35)` |

O teste acrescenta 350 ms deliberadamente. O span do driver inclui espera pela resposta e custos de comunicação. A diferença de cerca de 6 ms entre o span externo e o interno é tempo fora do intervalo SQL observado, não um perfil completo de todas as funções. Na sua investigação de quatro segundos, se o span SQL for curto e o intervalo anterior longo, examine a aquisição de uma conexão. Se o span for longo, confronte com `pg_stat_activity` e `pg_blocking_pids` no mesmo instante. Uma trava não exige CPU alta.

## Leia o painel que existe

`obs/prometheus.yml` consulta `/metricas` de cada API a cada três segundos. O arquivo `obs/paineis/travessa.json` preserva o prefixo de métricas `patio_` para aproveitar o contrato anterior. A fonte `patio-prom` aponta ao servidor local. O provisionamento do Grafana carrega o painel e o script consulta sua existência usando a credencial descartável, sem imprimi-la. Como o perfil não publica portas, o gráfico não aparece na rede pessoal. Para explorar visualmente em um Grafana de laboratório próprio, importe o JSON, associe a fonte Prometheus com esse UID ou ajuste a fonte no JSON e use as consultas abaixo. Não envie dados reais para uma instalação pública.

```promql
histogram_quantile(0.95, sum by(le,app) (rate(patio_http_seconds_bucket[5m])))
sum by(app) (rate(patio_erros_total[5m]))
changes(patio_inicio_seconds[30m])
patio_conexoes
up
```

São cinco expressões independentes. A primeira conserva `le`, o limite superior cumulativo de cada balde do histograma. Primeiro calcula a taxa por série, depois agrega e estima o quantil. A segunda conta 5xx por segundo gerados pela API. Uma pane antes dela pode deixar essa taxa em zero. A terceira procura mudanças no instante de início. A quarta conta as conexões com o banco e a conta atuais, separadas pelo nome de aplicação de cada nó. Inclui sessões ociosas do pool e a própria consulta. Sem o filtro de `application_name`, duas APIs com o mesmo login mostrariam o total em duplicidade. A quinta mede o sucesso da coleta. No ensaio, ambas as coletas estavam em 1. Use em A uma leitura direta para examinar os pontos sem abrir o painel.

```bash
# A
docker exec -i "travessa-${LAB:?defina a bancada principal}-cliente-1" curl -fsSG \
  --data-urlencode 'query=patio_conexoes' http://127.0.0.1:9090/api/v1/query
```

Espere algumas coletas antes de interpretar taxas e pelo menos uma janela cheia para decidir com base nos cinco minutos. Os rótulos representam aplicações. Identificadores individuais pertencem aos logs e traces. Transformar cada ID em série cria consumo crescente de memória. O backend de traces é efêmero. A retenção do Prometheus está limitada a duas horas no ensaio. Proteja painéis e traces. Atributos e consultas podem revelar dados de negócio.

Após `./m observar`, rode `./m lab carga api` e `./m lab carga web`. O roteiro automático faz as duas medições se a observação estiver ligada. Verifique que as leituras úteis continuam passando. Para atribuir uma diferença de tempo à coleta, mantenha a mesma versão, dados e topologia e compare execuções próximas com e sem a coleta. A comparação histórica a seguir investiga outra pergunta.

## Compare o que foi mantido constante

Na passagem automatizada de revisão mantivemos o mesmo banco com um item inicial, a mesma versão, rota, autoridade TLS e demanda de três inícios por segundo. As duas amostras de API vieram antes das mudanças de sessão e esquema. O gerador e os serviços dividiram uma máquina Linux x86-64 com 12 processadores lógicos visíveis e cerca de 7,5 GiB de memória visível. O ambiente tinha outros processos. O ensaio não reservou uma CPU exclusiva nem reproduziu VMs independentes.

| Destino | Réplicas | Chamadas úteis | Mediana | p95 | p99 |
| --- | ---: | ---: | ---: | ---: | ---: |
| API | 1 | 30 | 4,16 ms | 5,48 ms | 5,59 ms |
| API | 2 | 31 | 4,40 ms | 5,60 ms | 7,45 ms |
| HTML | 1 | 31 | 11,44 ms | 13,00 ms | 14,23 ms |
| HTML | 2 | 31 | 11,66 ms | 16,02 ms | 20,57 ms |

Uma primeira dupla de medições do HTML tinha p95 de 12,73 e 15,21 ms. Outra deu 13,98 e 24,33 ms. A variação é grande diante da diferença que gostaríamos de explicar. O roteiro automatizado privilegia uma passagem curta para conferir o contrato. A comparação de capacidade exige repetir o aquecimento do capítulo 3 para ambos, alternar a ordem, registrar o uso do host e aumentar gradualmente a demanda **dentro dos limites do laboratório**. Não houve demonstração de vazão máxima. O que já comprovamos foi continuidade parcial durante a queda de um processo.

## Faça o segundo processo piorar o serviço

Cada instância tem pool de até quatro conexões. O login admite doze. Esse teto inclui cópias antigas que ainda não devolveram as conexões. Se o limite fosse menor que a soma dos clientes ativos, a nova réplica poderia ficar viva mas sem condições de atender. Em A, com db02 como único primário, execute a prova curta. Ela funciona sem observação também.

```bash
(
  set -euo pipefail
  : "${LAB:?defina a bancada principal}"
  # A, somente bancada descartável após o capítulo 9
  bash ops/limite
  ./m lab sql db02 -c "SELECT rolconnlimit FROM pg_roles WHERE rolname='app_tarefas'"
  ./m lab estado
)
```

Parar o contêiner e retirar o destino da rotação são dois acontecimentos. O que significa receber 503 enquanto o HAProxy ainda pode escolher a segunda API parada? Esse resultado, sozinho, não diz nada sobre a cota do banco. Por isso esperamos `api app02 DOWN` e exigimos uma resposta de `app01` antes de mudar o limite.

Agora o roteiro reduz a cota para uma conexão. A primeira API precisa continuar atendendo. Iniciamos a segunda e consultamos diretamente sua porta até que o processo responda. Na revisão sua vivacidade respondeu 200 e a prontidão 503. Voltamos à entrada comum e conferimos que `app01` continua servindo. Assim, você consegue distinguir a falta de uma conexão nova de uma indisponibilidade geral. Reduzir uma cota não encerra conexões antigas. A primeira pode conservar mais de uma. Verifique quem já estava conectado. Um erro na aquisição também pode fazer `/metricas` falhar. O script repõe doze e liga os dois serviços. Se interrompido, execute em A `./m lab sql db02 -c 'ALTER ROLE app_tarefas CONNECTION LIMIT 12'`, depois `./m lab dc start api02 web02` e aguarde a prontidão. Não altere limites de uma instância real para imitar a cena.

## A conta das conexões durante uma atualização

Oito conexões cabem em doze. Então por que uma troca de versão pode esgotar o login? Refaça a conta com **processos ao mesmo tempo**, incluindo o que já saiu da rotação mas ainda termina um pedido. Dois processos com pools de quatro dão um teto de oito. Se um terceiro entrar antes que o primeiro devolva as conexões, o teto combinado chega a doze. Se outra tarefa usar o mesmo login e ocupar duas vagas, a demanda potencial é catorze. Um pool permite abrir até o limite. Ele não reserva todas as vagas na partida.

Anote os tempos da fila na aplicação, da aquisição da conexão e da execução SQL. Com CPU baixa e requisições lentas, uma fila antes da consulta pode deixar o banco aparentemente ocioso. Se a conexão já existe e a consulta aguarda uma trava, aumentar o pool pode colocar mais participantes na espera. Primeiro localize a fila. Depois decida se precisa terminar uma transação, limitar concorrência, reduzir o trabalho de cada pedido ou separar tarefas de fundo.

Faça uma última previsão. Se `/api/pronta` também usa uma conexão e ambas as réplicas compartilham o mesmo recurso esgotado, retirar as duas não cria uma vaga imediatamente. Reiniciar todas perde pedidos em voo e pode iniciar uma corrida de reconexões. Preserve a verificação de vida barata, limite o trabalho caro e observe a retomada gradual. Registre também pedidos recusados. A latência dos que sobraram pode melhorar justamente porque muitos foram descartados. Veja a discussão sobre [sobrecarga e filas](https://sre.google/sre-book/handling-overload/).

## Versões e fontes

OpenTelemetry .NET 1.22.0, instrumentação ASP.NET Core 1.21.0, Jaeger 2.23.0, Prometheus 3.17.0 e Grafana 13.4.0. Consulta em 18/12/2026. [OpenTelemetry](https://opentelemetry.io/docs/languages/dotnet/traces/getting-started-aspnetcore/) · [traces Npgsql](https://www.npgsql.org/doc/diagnostics/tracing.html) · [Jaeger](https://www.jaegertracing.io/docs/2.23/getting-started/) · [PromQL](https://prometheus.io/docs/prometheus/latest/querying/functions/) · [Grafana](https://grafana.com/docs/grafana/latest/administration/provisioning/).

## Sua vez

Anote no caderno `observar|limite) exec bash "ops/$acao" "$@" ;;` e atualize a ajuda. Compare os efeitos de retirar uma API e os de retirar somente o Prometheus. Em A use `./m lab dc stop prom` e `./m lab dc start prom` apenas se instalou a extensão.

### Depois da tentativa

Sem Prometheus, o histórico tem uma lacuna e a oficina pode continuar atendendo. Sem API saudável, podem sobrar gráficos de uma aplicação que não consegue gravar. Registre três decisões independentes, sobre capacidade, tempo de resposta e disponibilidade. Para a oficina, as medições justificam estudar a segunda réplica pela tolerância a falhas. Ainda não justificam prometer mais rapidez.

[Baixar todos os arquivos do Travessa](arquivos/travessa.tar.gz) · [Voltar ao sumário](Sum%C3%A1rio.md)
