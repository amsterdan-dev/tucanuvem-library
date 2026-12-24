# 8. Um site lento e quatro suspeitos

Abrir a lista demorou quatro segundos. O catálogo respondeu de imediato. Há pelo menos quatro suspeitos, a rede de entrada, o Node que monta a página, a API e o banco. Se começarmos com um gráfico de CPU da máquina inteira, qual deles conseguiremos inocentar?

## Preserve o intervalo da queixa

Anote em UTC o minuto, o host, o caminho, a revisão e se a pessoa tentou ler ou escrever. Evite registrar credenciais, corpos de formulários e dados pessoais. Compare os dois sites no mesmo instante. Um caminho saudável no vizinho reduz a chance de queda completa do proxy, mas um bloco de configuração ainda pode estar errado.

```bash
# B
date -u
uptime
free -h
df -h /
df -i /
sudo journalctl -k --since '20 min ago' -p warning --no-pager
```

```bash
# R
docker stats --no-stream
docker compose logs --since 20m --tail 80 porta
./m app tarefas logs --since 20m --tail 80 web api
docker compose exec -T db psql -X -U postgres -d tarefas < db/diagnostico.sql
```

`free` separa memória livre da disponível após reaproveitar parte do cache. `df -i` detecta falta de entradas de arquivo mesmo com bytes disponíveis. `--no-stream` tira uma amostra. Sem histórico ela não reconstitui um pico. O middleware da API emite `X-Pedido` e escreve o identificador no log com status e duração. Procure esse valor numa resposta direta da API. A chamada SSR nasce no Node e pode ter outra identificação. Não prometa uma correlação de ponta a ponta que ainda não instrumentou.

Use o nome DNS que você configurou no certificado. Mesmo que já tenha usado `SITE` na aula 4, confirme o domínio novamente. Não reutilize o endereço IP literal daquele exercício.

```bash
# C, se já existe um site de estudo com HTTPS conferido
read -r -p 'Domínio do site de estudo, sem https://: ' SITE
curl -sS -o /dev/null -w 'dns=%{time_namelookup} tcp=%{time_connect} tls=%{time_appconnect} primeiro=%{time_starttransfer} total=%{time_total}\n' "https://$SITE/api/pronta"
curl -sS -u operador -o /dev/null -w 'status=%{http_code} primeiro=%{time_starttransfer} total=%{time_total}\n' "https://$SITE/"
```

O curl solicita a senha na segunda consulta. Os tempos em segundos são acumulados desde o início. Subtraia o tempo de conexão do de conclusão do TLS para estimar o trecho de negociação. Não some todos. Se `/api/viva` responde logo e `/api/pronta` demora, observe o banco. Se apenas a página atrasa, compare a rota de itens autenticada com a resposta interna do Node. Se ambos demoram antes do TCP, investigue resolução e rota.

## Escolha o que vai guardar

![O Prometheus coleta os dados locais. Um observador externo testa o caminho público até o Caddy.](imagens/desenho-08.png)

O desenho mostra a direção dos dados. Prometheus inicia as leituras periódicas, *scrapes*. Cada amostra tem instante, valor e rótulos. O Node Exporter expõe informações da máquina Linux, apesar do nome não mede especificamente Node.js. Grafana consulta a série guardada pelo Prometheus. O observador externo tem outra tarefa, perceber a ausência da máquina inteira.

Em `api/Sinais.cs`, o contador `patio_erros_total` acumula respostas 5xx produzidas pela API. Um 502 gerado antes pelo Caddy não incrementa esse número. `patio_inicio_seconds` é o instante de início do processo. Uma mudança sugere substituição ou reinício. `patio_conexoes` conta as sessões visíveis da conta no banco, inclusive a leitura da própria métrica. É um valor instantâneo, *gauge*. Um banco indisponível também pode derrubar essa coleta. A rota `/metricas` fica fora do histograma para não medir a própria medição.

Se começou do zero para praticar esta parte, use `bash scripts/etapa 07` e exporte o nome impresso. As etapas 08 e 09 já prepararam a observação. Nesse caso use as medições que elas imprimiram e pule o bloco seguinte.

```bash
# A, guarde a primeira amostra para o capítulo 9
bash laboratorio/lab medir
docker run --rm --network none --entrypoint promtool \
  -v "$PWD/obs:/etc/prometheus:ro" prom/prometheus:v3.17.0 check config /etc/prometheus/prometheus.yml
bash laboratorio/observar
```

`./m lab medir` faz 20 pares de leituras e mostra os contêineres do ensaio. `./m observar` é o atalho para a última linha. Execute uma vez. O laboratório adapta os alvos para loopback e o intervalo de 15 para três segundos. Valida as regras, inicia os três serviços e consulta o painel e as oito expressões. Por isolamento, o exportador não recebe a raiz nem o espaço de processos da máquina pessoal. O disco observado pertence ao sistema de arquivos visível no contêiner. Não interprete CPU e memória dessa bancada como medidas exclusivas do Pátio.

## Leia um percentil sem inventar precisão

Um histograma conta durações até limites cumulativos, `le` na notação do Prometheus. Uma resposta de 30 ms entra nos baldes de 50 ms, 100 ms e superiores. O percentil 95 é o valor até o qual ficaram aproximadamente 95% das observações. A consulta do painel é esta.

```promql
histogram_quantile(0.95, sum by(le,app) (rate(patio_http_seconds_bucket[5m])))
```

`rate` estima a taxa por segundo em cada série nos últimos cinco minutos, levando em conta reinícios de contador. Somamos por limite e aplicação antes de calcular o quantil. Fazer a média dos percentis de dois processos ignoraria quanto tráfego cada um atendeu. Em uma execução as duas estimativas foram 0,0095 segundo. Com as observações concentradas no primeiro balde, até 10 ms, o algoritmo interpola. Não medimos cada pedido com precisão de meio milissegundo. A janela inicial também continha poucos segundos de dados. As sondas de saúde entram no conjunto. Observe volume e duração juntos.

| Pergunta | PromQL do painel | Cuidado |
| --- | --- | --- |
| Há 5xx na API? | `sum by(app) (rate(patio_erros_total[5m]))` | É taxa por segundo, não porcentagem |
| O processo mudou? | `changes(patio_inicio_seconds[30m])` | Pode perder trocas entre coletas |
| Há sessões acumuladas? | `patio_conexoes` | Compare com atividade e bloqueios |
| Quanto tempo a CPU deixou de estar ociosa? | `100 * (1 - avg(rate(node_cpu_seconds_total{mode="idle"}[5m])))` | Inclui esperas distintas de execução útil |
| Que memória deixou de estar disponível? | `node_memory_MemTotal_bytes - node_memory_MemAvailable_bytes` | Não some com a memória dos contêineres |
| Quanto cabe na raiz? | `node_filesystem_avail_bytes{mountpoint="/"}` | Verifique também partições de dados separadas |
| A coleta funcionou? | `up` | Um alvo removido pode desaparecer por completo |

Na primeira revisão faltou a série de disco. O exportador filtrava o tipo de filesystem da bancada. Só no laboratório ajustamos a exclusão para incluir essa montagem. Um painel vazio pede conferir o alvo, os rótulos e o dado bruto. Interpretá-lo como zero provocaria um alarme falso.

## Instale a extensão somente se puder sustentá-la

```bash
# R, opcional depois da medição inicial e da análise dos privilégios
docker compose -f obs/compose.yaml config -q
docker compose -f obs/compose.yaml up -d node
docker compose -f obs/compose.yaml up -d prom
curl -fsS 'http://127.0.0.1:9090/api/v1/query?query=up'
docker compose -f obs/compose.yaml up -d grafana
```

Espere duas coletas e confira três alvos com valor 1. O exportador de servidor recebe `pid: host` e `/:/host:ro,rslave`. Ler a árvore do host ainda é poder sensível. Revise a imagem, as montagens e as séries. Omita o exportador se esse acesso for inaceitável e remova o alvo e os alertas correspondentes. Prometheus acessa ambas as redes de frente. Restrinja quem administra essa instância.

```bash
# A, apenas para o servidor administrado por você
ssh -N -i ~/.ssh/patio_admin -L 127.0.0.1:3300:127.0.0.1:3300 \
  -L 127.0.0.1:9090:127.0.0.1:9090 operador@"$IP"
```

Os serviços escutam no loopback do servidor. `-L` cria túneis locais e `-N` dispensa shell. Abra `http://127.0.0.1:3300` no computador pessoal. Use `admin` e a senha inicial de `.segredos/grafana` transferida por canal seguro para o gerenciador de senhas. A inicialização não redefine uma conta em volume existente. `obs/provisioning` registra a fonte e o painel `obs/paineis/patio.json` automaticamente. Encerre o túnel com Ctrl+C.

## De quem é o próximo passo?

As regras de `obs/alertas.yml` esperam dois minutos de coleta falha, mais de três erros em cinco minutos sustentados por um minuto, raiz abaixo de 15% livres durante cinco minutos ou memória disponível abaixo de 10% durante dez. Confira alvo e rota, bloqueios, crescimento de arquivos ou registros de OOM, respectivamente. Ajuste a partir de histórico e tempo para intervir. As regras aparecem no Prometheus. Para entregar mensagens conecte um Alertmanager com rota, destinatário, agrupamento e teste de recebimento ou configure alertas de Grafana com um ponto de contato. O exemplo não envia esses avisos sozinho.

Programe de outra rede uma consulta HTTPS a cada minuto por site, exigindo status 200 e identidade correta. Após falhas consecutivas, avise o responsável por um canal independente. Teste retirando apenas um alvo de ensaio. Se falta explicar onde o Node gastou tempo entre serviços, adicione spans de OpenTelemetry, intervalos correlacionados por um trace. Se a mesma leitura cara domina depois de corrigir o plano SQL, discuta Redis, o prazo de validade e quem invalida o cache na escrita. Uma trava de migração não se resolve adicionando um cache.

Para a extensão, adicione `observar) exec bash laboratorio/observar "$@" ;;` ao caderno e `observar` e `lab medir` à ajuda.

## O painel fica verde enquanto o cliente espera

Em cinco minutos Tarefas recebeu dez pedidos e falhou em três. Catálogo recebeu dez mil e falhou em quatro. Na conta simples são **30%** e **0,04%**. Uma regra baseada só em “mais de três” pode chamar para Catálogo e deixar Tarefas de fora. A regra do projeto usa `increase`, que estima o incremento na janela, e ainda exige persistência. Esse exemplo de contagem explica a limitação do critério, sem prever exatamente o instante do alerta.

Pense agora num período com zero tráfego. Zero falhas pode significar que ninguém chegou ao servidor. Um observador fora da VPS pode tentar, a cada minuto, os dois domínios com certificado verificado. Para cada um, compare 200 e identidade em `/api/pronta`, depois 401 sem credencial em `/api/itens`. Um 200 nessa segunda prova exige contenção imediata. Para uma falta de resposta, confirme em outra rede e compare as últimas tentativas. Use uma operação de leitura controlada para testar também o HTML sem gerar registros artificiais a cada minuto.

Faça o ensaio só na bancada descartável em A. Uma pausa preserva o contêiner da entrada. Parar o processo removeria o contêiner. Use o nome exportado e confirme antes que ele é o desta bancada.

```bash
(
  set -eu
  porta="patio-${PATIO_LAB:?}-porta"
  test "$(docker inspect -f '{{index .Config.Labels "tucanuvem.patio"}}' "$porta")" = "$PATIO_LAB"
  docker pause "$porta"
  trap 'docker unpause "$porta"' EXIT
  status=0
  consulta() {
    docker run --rm --network "container:patio-$PATIO_LAB-db" \
      mcr.microsoft.com/dotnet/sdk:10.0.405 curl -fsS --max-time 2 "$1"
  }
  consulta http://127.0.0.1:18081/api/pronta || status=$?
  test "$status" = 28
  interna=$(consulta http://127.0.0.1:8081/api/pronta)
  grep -q tarefas <<< "$interna"
  echo "Entrada sem resposta e API interna pronta"
)
./m lab testar
```

A primeira chamada deve esgotar o prazo. A resposta interna deve indicar Tarefas. A saída do bloco retoma a entrada. Confira a mensagem e o sucesso do teste nos dois módulos antes de avançar. Se perdeu a sessão com a entrada pausada, confirme o nome da bancada e o estado com `docker inspect -f '{{.State.Paused}}' "patio-${PATIO_LAB:?}-porta"`. Se for `true`, use `docker unpause "patio-${PATIO_LAB:?}-porta"` e repita `./m lab testar`.

Em uma operação real, acompanhe também uma sonda externa. Se o painel externo ficar vermelho e a API verde, comece por nome, TLS e proxy. Se ambos falharem, procure a dependência comum. Se a coleta parar, o gráfico pode até exibir o último valor conhecido. Confira a idade da amostra e mande o aviso por um canal que sobreviva à perda da VPS.

Para cada sinal escreva uma providência possível às três da manhã. Um alerta sem rota de entrega, ou que manda investigar sem informar o site e a hora, é um teste incompleto. Registre duração e identificador de correlação. Evite usar nomes de clientes, consultas completas, cookies ou tokens como etiquetas e proteja a retenção dos registros. Saiba mais sobre [sinais percebidos pelo usuário e medidas internas](https://sre.google/sre-book/monitoring-distributed-systems/).

## Fontes e versões

Consulta em 18/12/2026. Prometheus 3.17.0, Grafana 13.4.0, Node Exporter 1.9.1 e métricas próprias em .NET 10. [PromQL](https://prometheus.io/docs/prometheus/latest/querying/functions/), [exportador](https://prometheus.io/docs/guides/node-exporter/), [Grafana](https://grafana.com/docs/grafana/latest/administration/provisioning/), [regras](https://prometheus.io/docs/prometheus/latest/configuration/alerting_rules/), [métricas nativas do ASP.NET Core](https://learn.microsoft.com/en-us/aspnet/core/log-mon/metrics/built-in?view=aspnetcore-10.0), [traces](https://opentelemetry.io/docs/concepts/signals/traces/) e [cache](https://redis.io/docs/latest/develop/use/client-side-caching/).

## Sua vez

Anote a ordem esperada de mudanças em `up`, 5xx e p95 se o Caddy perder só a rota para a API. Compare com a espera SQL do capítulo 5.

### Depois da tentativa

Se o Prometheus ainda alcança a API, `up` pode ficar em 1 enquanto o cliente recebe 502. Com a trava, a API recebe o pedido e pode contar 503 e duração alta. Preserve a sonda externa e o log da porta para distinguir os casos.

[Baixar os exemplos do Pátio](arquivos/patio.tar.gz) · [Voltar ao sumário](Sum%C3%A1rio.md)
