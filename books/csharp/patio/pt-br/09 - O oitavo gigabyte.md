# 9. O oitavo gigabyte

O catálogo abre rápido. O painel novo também. Uma semana depois, as duas aplicações reiniciam no horário do backup. A máquina “tem 8 GB” nos três momentos. O que mudou foi a coincidência entre tarefas e o custo de manter o histórico.

## Comece pelos compromissos simultâneos

Um limite de memória é um teto para um grupo de processos. O kernel os organiza em *cgroups* para contabilizar e controlar recursos. Um teto não reserva espaço livre para quando o processo precisar crescer. Se todos os limites somarem mais que a memória utilizável, estamos apostando que os picos não ocorrerão juntos.

![A memória da máquina atende o sistema, os serviços e a observação. É preciso deixar espaço para picos de cópia e troca de versão.](imagens/desenho-09.png)

Use `free -m` em B e substitua o total abaixo pelo que o sistema realmente vê. Trabalhe em MiB. O exemplo usa um teto de planejamento conservador de **7.500 MiB**, que você deve reduzir se a medição for menor. As linhas de cache, sistema e picos são hipóteses de trabalho. O kernel distribui a memória dinamicamente.

| Destino | MiB | Natureza |
| --- | ---: | --- |
| PostgreSQL | 1.536 | Teto, inclui buffers compartilhados e processos |
| Duas APIs | 1.024 | 512 por processo de serviço |
| Dois frontends | 768 | 384 por serviço |
| Caddy | 256 | Teto |
| Prometheus, Grafana e exportador | 1.024 | 512 + 384 + 128, opcionais |
| Ubuntu, Docker e administração | 900 | Reserva inicial a conferir |
| Cache recuperável desejado | 850 | Meta de trabalho |
| Cópia, substituição e picos | 800 | Reserva inicial |
| Margem ainda sem destino | 342 | Saldo do cenário |

Some primeiro os serviços essenciais, 3.584 MiB. Com observação são 4.608 MiB. A margem de 342 MiB não é uma leitura de memória livre. Se o sistema já usa 1.200 MiB fora dos limites, você consumiu quase todo esse saldo. O servidor de banco configura `shared_buffers=256MB` dentro do seu limite. Não acrescente esse valor de novo. Operações de ordenação e hash podem alocar memória por operação e por conexão. Multiplicar uma média de ontem pelo número de serviços de amanhã esconde esse risco.

## Repita uma carga pequena antes e depois

```bash
# A, se já concluiu o capítulo 8, aproveite os dois registros feitos ali
ids=$(docker ps -q --filter "label=tucanuvem.patio=${PATIO_LAB:?}")
if [[ -n $ids ]]; then
  docker stats --no-stream --format '{{.Name}} {{.MemUsage}} {{.CPUPerc}}' $ids
fi
./m lab medir
```

Só meça com a bancada ativa. Para outra medição, em uma nova janela use `bash scripts/etapa 08`. Exporte ali o nome impresso e use `./m lab parar` nessa janela ao terminar. Volte à janela da bancada original e confira `printenv PATIO_LAB`. O nome anterior pode ser diferente de `estudo`. Para observar o processo completo com encerramento dos contêineres, use `bash scripts/roteiro` em uma bancada própria.

Em uma execução de `scripts/roteiro` somamos a coluna de uso da memória dos contêineres selecionados logo após as mesmas 20 leituras de itens em A e 20 páginas em B. Valores arredondados em MiB.

| Amostra | Seis serviços iniciais | Três observadores | Soma |
| --- | ---: | ---: | ---: |
| Antes | 184,4 | ausentes | 184,4 |
| Depois | 197,1 | 313,6 | 510,6 |

Os totais usam os valores sem arredondar. A diferença de cerca de 326,2 MiB inclui Grafana iniciando, novas conexões e mudança de estado dos próprios apps. Ainda não existia uma semana de métricas. O PostgreSQL descartável tem limite de 1 GiB e o Caddy local usa o limite do ambiente. O cliente Docker em Linux desconta cache de arquivos de sua apresentação de uso. Somar esses números e subtrair do total de `free` não produz uma contabilidade fiel. A utilidade do par é mostrar o custo incremental **naquele instante**.

Em uma VM de teste, faça três repetições após aquecimento e uma com cópia em andamento. Mantenha os dados e o ritmo de acesso comparáveis. Registre máximo de memória, mínimo disponível, CPU, p95, erros e tempo de cópia. Inclua também um período de repouso. Se o p95 piora só enquanto o restic lê dados, deslocar a janela pode ser mais barato que aumentar RAM.

## Uma morte com código 137

OOM significa *out of memory*. Um processo pode atingir o limite de seu cgroup enquanto o host ainda tem memória. Em outra situação a pressão é global e o kernel escolhe uma vítima. O código 137 é compatível com SIGKILL, encerramento forçado. Ele sozinho não identifica a causa.

```bash
# R
id=$(./m app tarefas ps -aq api)
docker inspect -f '{{.State.OOMKilled}} {{.State.ExitCode}} {{.RestartCount}}' "$id"
journalctl -k --since '2 hours ago' | grep -Ei 'oom|out of memory|killed process'
free -m
swapon --show
vmstat 1 6
```

Inspecione o contêiner que sofreu a falha antes de recriá-lo. O novo tem outro histórico. Em `vmstat` ignore a primeira média desde a inicialização e acompanhe `si` e `so`, páginas que entram e saem de swap por segundo. Swap usa armazenamento como apoio à memória e pode amortecer uma rajada. Troca contínua compete com o disco do banco e aumenta latência. Não a conte como RAM rápida. Verifique se existe e como os limites de memória e swap do Docker se comportam no kernel escolhido antes de alterar a política.

Para CPU, 100% em `docker stats` representa aproximadamente um processador lógico ocupado. Uma máquina com duas vCPUs pode mostrar processo acima de 100%. O painel do capítulo anterior usa média normalizada dos processadores. Consulte também `wa` e `st` em `vmstat`, espera por I/O e tempo de execução retirado pelo hipervisor. Compare janelas longas e limites da provedora. Um pico de um segundo durante startup não justifica migrar de plano.

## Divida o disco antes que o disco decida

Se a raiz realmente tiver 90 GiB utilizáveis, um planejamento inicial pode destinar 12 ao sistema, 12 às imagens e cache de construção, 32 ao banco e WAL, 10 aos dumps temporários, 4 aos logs, 4 às métricas e 16 de margem. Some 90. Não há quotas implícitas. Um banco de 32 GiB pode produzir dumps maiores que a verba de 10. Meça a maior cópia e reserve espaço adicional antes de executá-la. Recupere em outro destino para evitar duas instâncias concorrendo no mesmo disco cheio.

```bash
# R
df -h / /var/backups
df -i /
docker system df -v
docker image ls --digests
docker ps -a --size
journalctl --disk-usage
docker compose exec -T db psql -X -U postgres -d tarefas < db/diagnostico.sql
```

O driver `local` gira os logs de cada serviço com `max-size: 10m` e `max-file: 3`. Nove contêineres dão uma ordem de grandeza de 270 MB de segmentos, além de metadados, compressão e logs externos. Isso não limita o journal. O Prometheus mantém até sete dias ou o limite de tamanho de 2 GB, o que atingir primeiro. Reserve espaço para WAL e compactação. Se o histórico desaparece cedo, avalie volume de séries e frequência de coleta. Nunca use o identificador de cada pedido como rótulo.

Antes de limpar, faça um inventário dos digests em uso, anterior e necessário à restauração. Identifique camadas compartilhadas e confira se a outra versão pode ser recuperada. Para uma imagem específica sem consumidores nem função de recuo use em R `docker image rm "$IMAGEM_REVISADA"` com a referência exata já conferida, sem forçar. Para logs altere retenção na origem. Não remova arquivos de dentro de `/var/lib/docker`, segmentos WAL ou volumes supostamente órfãos. Uma limpeza ampla pode apagar o único caminho de volta.

## O download que mudou a conta da VPS

A oficina colocou fotos de 2 MB numa página. Cada visita carrega quatro fotos novas. Com 2.000 visitas por dia, só elas representam `2 × 4 × 2.000 = 16.000 MB` por dia. Em 30 dias são **480 GB** decimais, antes do resto da página, transferências de cópias e repetições. Se o número de visitas aumentar vinte vezes, o cálculo passa a 9,6 TB. Compare com a franquia, direção de tráfego contabilizada, período de renovação e comportamento ao excedê-la no seu contrato. Esta é uma hipótese de capacidade para um site com fotos maiores. O anexo de estudo do Pátio aceita apenas 65.536 bytes.

Confira três números diferentes. O volume mensal orienta custo. O pico por segundo decide se a conexão atende uma promoção. O espaço persistido decide quando o disco enche. O mesmo arquivo servido cem vezes ocupa um lugar no disco e pode atravessar a rede cem vezes. Cache no navegador ajuda em visitas repetidas. Redimensionar antes de servir ajuda até o visitante novo. Para objetos públicos muito acessados, uma rede de distribuição pode aproximá-los do usuário. Se misturar conteúdo autenticado com cache compartilhado sem uma política correta, pode entregar a página de outra pessoa. Comece pelos arquivos públicos versionados.

### Qual recurso acabou primeiro?

Durante a cópia das 02h15 o tempo de resposta triplica. CPU ainda está livre. O disco comporta mais 30 GiB. Comprar mais memória resolveria? Compare o mesmo intervalo com um período sem cópia, usando `vmstat 1`, `docker stats --no-stream` e os tempos das requisições. Ignore a primeira linha de médias desde o boot do vmstat ao comparar amostras. Uma fila de I/O e leituras lentas durante a exportação sugerem disputa por acesso ao disco mesmo com muitos bytes livres. Em ambiente de teste, desloque só o horário e repita a carga. Se a lentidão acompanha a cópia, avalie espaçar trabalhos e usar um destino diferente antes de trocar o plano. Não suprima a única cópia para melhorar o gráfico.

## A rotina que justifica uma compra

Toda semana confronte a idade da última cópia com o RPO, revise erros, reinícios, crescimento, expiração TLS e atualizações pendentes. Todo mês execute uma restauração, compare picos e tendências, revise acesso e imagens retidas, confirme o prazo do domínio e do plano, custo de armazenamento, tráfego e saldo de automação. Registre a data de renovação e a pessoa responsável. Alerte antes de vencer.

Se a consulta é ruim, corrija o plano. Se o painel consome a margem sem apoiar decisões, reduza retenção ou retire só a extensão com `docker compose -f obs/compose.yaml stop` em R, preservando monitoramento externo. Se uma carga legítima, já otimizada, ainda viola o objetivo com frequência e os picos coincidem, dimensione uma máquina maior ou separe o recurso dominante. Repita o mesmo teste após a mudança.

## Fontes e versões

Consulta em 18/12/2026. Docker Engine 29.10.2 e Prometheus 3.17.0. [Limites e swap](https://docs.docker.com/engine/containers/resource_constraints/), [logs locais](https://docs.docker.com/engine/logging/drivers/local/), [armazenamento de métricas](https://prometheus.io/docs/prometheus/latest/storage/) e [uso do disco Docker](https://docs.docker.com/reference/cli/docker/system/df/). Os orçamentos são hipóteses, as duas amostras vieram da bancada.

## Sua vez

Suponha que o disco tenha 18 GiB livres e cresça 0,8 GiB por dia. A próxima cópia precisa de 8 GiB temporários. Queremos conservar 6 GiB livres mesmo durante a cópia. Quando a intervenção vence?

### Depois da tentativa

Sobram 4 GiB para crescimento até o limite, cerca de cinco dias. Intervenha antes, com margem para variação e janela de mudança. Uma previsão que usa os 18 GiB inteiros promete mais de vinte dias e deixa a próxima cópia sem espaço.

[Baixar os exemplos do Pátio](arquivos/patio.tar.gz) · [Voltar ao sumário](Sum%C3%A1rio.md)
