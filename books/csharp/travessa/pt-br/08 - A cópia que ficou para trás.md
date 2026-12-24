# 8. A cópia que ficou para trás

Bia recebe a confirmação de “verniz”. Duas janelas da oficina mostram resultados diferentes. As duas sabem ler o banco e nenhuma recebeu um erro de conexão. Se você mandar a próxima leitura para uma cópia, quais condições precisam ser verdadeiras para prometer que a tarefa já estará lá?

## A fila entre dois discos

WAL é *write-ahead log*. Antes de uma página de dados alterada ser persistida no arquivo correspondente, a descrição necessária à recuperação deve estar registrada. Numa instalação com os padrões de durabilidade do exercício, o primário pode confirmar o commit depois de tornar o WAL local durável. Ele não precisa esperar que uma réplica assíncrona aplique a mudança.

![Depois de enviado ao seguidor, o registro precisa chegar, ser persistido e reaplicado antes da nova leitura.](imagens/desenho-08.png)

Esses estados distinguem três perguntas. O dado sobrevive à queda do processo? A segunda máquina recebeu os bytes? Uma nova consulta nela já enxerga a tarefa? Em `pg_stat_replication` observe `sent_lsn`, `write_lsn`, `flush_lsn` e `replay_lsn`. LSN, *log sequence number*, é uma posição na sequência de WAL. Compare posições da mesma história de banco. Depois de uma promoção podem existir linhas do tempo diferentes.

Uma réplica física começa com uma cópia de base do cluster. O processo receptor recebe os registros seguintes por streaming, um fluxo contínuo. O processo de recuperação reaplica as mudanças. `pg_basebackup` copia a instância inteira, inclusive os papéis. A segunda máquina precisa usar a mesma versão principal do PostgreSQL e ambiente binário compatível. Não copie um diretório de dados ativo com um comando de arquivos comum.

## Prepare o destino correto

Abra `db/copiar`. O script exige um diretório vazio, cria um arquivo de senha restrito ao usuário postgres fora do diretório de dados e executa a cópia como esse usuário. Na imagem PostgreSQL 18 o caminho é `/var/lib/postgresql/18/docker`. O volume pertence à VM ou ao projeto de destino. A pasta intermediária precisa permitir a passagem. Uma primeira montagem editorial criou a pasta `18` pertencente a root com modo 700. O dono de `docker` não conseguia chegar até ela. A correção ajustou o dono das duas pastas específicas. Dar escrita para todo o sistema seria um risco inútil.

```bash
# A, confirme origem e política antes de criar a cópia
./m lab sql db01 -c 'SHOW wal_level'
./m lab sql db01 -c 'SHOW wal_keep_size'
./m lab sql db01 -c 'SELECT rolname, rolreplication, rolsuper FROM pg_roles WHERE rolname=$$fluxo$$'
```

`fluxo` tem LOGIN e REPLICATION e não é superusuário. Uma conta capaz de copiar o cluster tem acesso muito sensível, mesmo sem permissão rotineira de consulta. `db/hba.conf` restringe o cliente ao loopback da ilha e exige SCRAM. Em `vm/hba.conf` as regras de replicação aceitam só os pares .31 e .32. O primeiro campo de banco usa a palavra especial `replication`. A ordem importa, vale a primeira regra compatível. SCRAM autentica, mas o canal do laboratório está em uma rede isolada sem TLS entre servidores. Em uma implantação fora dela proteja também o transporte e a identidade do par.

Na bancada escolha a prova automatizada a seguir. Nas VMs use a montagem manual que vem depois. Não inicialize o secundário antes da cópia.

```bash
(
  set -euo pipefail
  : "${LAB:?defina a bancada principal}"
  # A, uma vez por estado inicial
  bash ops/replica
  ./m lab sql db01 < db/estado.sql
  ./m lab sql db02 -c 'SELECT pg_is_in_recovery(), pg_is_wal_replay_paused()'
)
```

O roteiro chama `pg_basebackup -w -D "$PGDATA" -R -X stream --checkpoint=fast` com uma origem fixa. `-w` não pede senha interativa. `-R` cria o sinal de standby e grava os parâmetros de conexão para a recuperação. `-X stream` recebe o WAL necessário à cópia em paralelo. O checkpoint rápido antecipa trabalho de disco. Compare o impacto antes de escolhê-lo em uma instância ocupada. Com duas conexões de replicação simultâneas, confirme a capacidade em `max_wal_senders`. O script inicializa db02 e exige `pg_is_in_recovery()` verdadeiro. Se vier falso, retire o novo processo e confira origem, volume e `standby.signal` antes de qualquer gravação.

## Uma leitura deliberadamente velha

Em `ops/replica`, antes do cadastro, `pg_wal_replay_pause()` solicita uma pausa. Esperamos `pg_get_wal_replay_pause_state()` retornar `paused`. Só então a API recebe `verniz` e confirma a operação. Consultamos a tabela de recibos em **conexões novas** para não confundir atraso com uma transação antiga que já possuía sua própria visão dos dados. O roteiro marca um alvo no diário depois da escrita. Ainda na pausa, exige que `pg_last_wal_receive_lsn()` tenha atingido esse alvo e `pg_last_wal_replay_lsn()` continue abaixo dele. Procure `WAL recebido, replay ainda atrás do alvo`. Se o receptor não chegar a tempo, a prova falha e a rotina de saída tenta liberar o replay.

A contagem no primário foi um e na cópia zero. Em uma execução o primário informou `streaming`, `async` e uma diferença de 1.696 bytes entre posição enviada e reaplicada. O receptor já podia ter persistido bytes suficientes e ainda devolver a versão antiga. A diferença em bytes inclui outras atividades. Dividi-la pelo tamanho médio de uma tarefa não mede quantos clientes seriam afetados.

```bash
# A, inspecione após a retomada automática
./m lab sql db02 -c "SELECT chave,id FROM patio.recibos WHERE chave='verniz'"
./m lab sql db01 -c 'SELECT application_name,state,sync_state,pg_wal_lsn_diff(sent_lsn,replay_lsn) FROM pg_stat_replication'
```

A liberação usa `pg_wal_replay_resume()`, inclusive na saída por erro do trecho protegido. Se o cliente que iniciou uma pausa for interrompido, confira o estado e execute em A `./m lab sql db02 -c 'SELECT pg_wal_replay_resume()'`. Pausar por muito tempo pode encher o disco do secundário.

Para saber se a cópia alcançou um evento, `ops/fluxo` pede ao primário um marcador de WAL com `pg_create_restore_point` depois do commit e aguarda `pg_last_wal_replay_lsn()` alcançar a posição retornada. O marcador tem nome único e exige privilégios administrativos. Em um ensaio anterior, uma posição de flush amostrada em meio à atividade não foi atingida dentro do prazo observado. Usar um registro explícito torna o ponto da prova identificável. O marcador sozinho não restaura arquivo algum. Há um prazo de espera e uma nova consulta de conteúdo.

Uma alternativa para leitura logo após escrita é mantê-la no primário. Outra é aguardar a réplica chegar à posição necessária e desistir em favor do primário quando o prazo terminar. Para relatórios que toleram defasagem, informe a idade observada. Tempo desde a última transação reaplicada também cresce quando o primário está simplesmente ocioso.

## Quantos segundos cabem em 48 MiB?

Abra `db/estado.sql` e procure `pg_wal_lsn_diff(sent_lsn,replay_lsn)`. Ele subtrai duas posições do diário. O resultado está em **bytes já enviados que ainda não aparecem como aplicados na informação do primário**. Inclui o efeito do tempo até receber notícias do seguidor. Não inclui o que o primário ainda nem enviou. Um campo nulo durante a conexão inicial não vale zero.

Imagine uma diferença de 48 MiB e uma réplica capaz de aplicar 12 MiB por segundo. Sem novas alterações levaria aproximadamente quatro segundos para alcançar aquele ponto. Agora o primário continua gerando 8 MiB por segundo e o envio acompanha a produção. A fila cai 4 MiB por segundo. Para alcançar a ponta móvel a previsão passa a doze segundos. Se a geração subir para 14, a fila aumenta 2 MiB por segundo. Esperar mais já não resolve. Os números são hipóteses constantes para raciocinar. Faça duas medições espaçadas antes de estimar a velocidade.

| Observação repetida | Onde investigar primeiro |
| --- | --- |
| O primário avança e o envio fica para trás | Capacidade de envio ou ausência do receptor |
| O envio avança e a gravação durável da cópia demora | Transporte, receptor, gravação em disco e tempo para devolver a posição |
| A cópia já persistiu o trecho e a aplicação não avança | Pausa deliberada, conflitos de recuperação ou capacidade de reaplicar mudanças |

Um *slot* físico permite que o primário retenha o diário de que a réplica ainda precisa. Se ela desaparecer durante um feriado, essa proteção pode consumir o espaço do próprio primário. Limitar o espaço retido pode obrigar a reconstruir o seguidor atrasado. Acompanhe espaço livre e posição necessária juntos. O nome “réplica” não promete retenção infinita. Consulte os [parâmetros de replicação do PostgreSQL](https://www.postgresql.org/docs/18/runtime-config-replication.html).

## O que o sincronismo compra?

Com `synchronous_standby_names` configurado para a réplica correta e `synchronous_commit=on`, um commit síncrono pode esperar o flush remoto. `remote_apply` exige também reaplicação na réplica síncrona. A confirmação fica mais cara. Sem o número requerido de réplicas aptas, gravações podem ficar esperando. Mudar só `synchronous_commit` sem selecionar réplicas síncronas não produz essa garantia remota. Mantenha o laboratório assíncrono para a prova de perda.

`wal_keep_size=64MB` dá margem para atraso curto. Não funciona como limite geral de armazenamento. Slots de replicação podem reter segmentos ainda necessários a uma réplica ausente. Um slot abandonado pode encher o primário. Aqui não usamos um slot permanente. Compare `pg_ls_waldir()` e `pg_replication_slots` ao longo do tempo. Se o segmento necessário foi reciclado e não há arquivo recuperável, faça uma nova cópia de base.

## A cópia também obedece ao erro

O script insere uma linha administrativa chamada “Amostra de descarte”, salva um dump customizado, espera a cópia e remove exatamente essa amostra em db01. O zero aparece também em db02. Depois restaura o dump em uma **terceira base vazia**, `conferencia`, na instância da bancada. É possível recuperar a linha ali.

```bash
# A, somente leitura após a prova
./m lab sql db02 -c "SELECT count(*) FROM patio.itens WHERE nome='Amostra de descarte'"
./m lab sql db01 -d conferencia -c "SELECT count(*) FROM patio.itens WHERE nome='Amostra de descarte'"
```

O segundo resultado deve ser um. A base de conferência usa os mesmos papéis e o mesmo disco. Esta experiência prova recuperação de um erro lógico, sem proteger contra perda do disco. Para isso guarde cópia externa, configuração, chaves e teste de recuperação em outra máquina.

## Em db02, do zero

No perfil padrão ligue apenas agora a VM db02. Use o pacote correspondente, a mesma versão do motor e a porta 5432 permitida entre os pares. Deixe a aplicação apontando para .31.

```bash
# R, somente db02 nova sem banco inicializado
docker compose run --rm -T --no-deps --entrypoint sh \
  -e ORIGEM=10.77.40.31 -e PORTA=5432 -e NO=db02 banco /copiar &&
  docker compose up -d banco
```

O script só termina com sucesso se a cópia concluir e houver `PG_VERSION` e `standby.signal` no diretório de dados. Se falhar, pare e preserve a evidência. Pular direto para a partida pode inicializar um banco gravável em um volume vazio. Só confira a réplica depois do sucesso.

```bash
# Espere o log indicar que a base aceita conexões de leitura.
docker compose logs --tail 12 banco
docker compose exec -T banco psql -X -U postgres -d tarefas -c 'SELECT pg_is_in_recovery()'
```

Exija `t` em `pg_is_in_recovery()`. Se o nó indicar `f`, mantenha-o fora do tráfego e pare o exercício. Em R de db01 use `docker compose exec -T banco psql -X -U postgres -d tarefas < estado.sql`. Repita a pausa e a retomada em db02 pelo psql administrativo, com uma tarefa fictícia criada pela entrada. Na bancada a porta da cópia é 5433. Em máquinas separadas ambas usam 5432.

### Quem pode ler todo o banco?

Uma cópia física leva o conjunto do servidor, inclusive dados de outras aplicações hospedadas nele. Trate a identidade de replicação como acesso altamente sensível. Mantenha-a separada da conta de consultas. Restrinja o endereço em `pg_hba.conf` e no filtro, proteja o arquivo de senha e planeje revogação quando uma réplica sair. A [ordem no arquivo](https://www.postgresql.org/docs/18/auth-pg-hba-conf.html) importa. Verifique qual regra casa primeiro com a conexão.

A ligação local da aula não valida a identidade de uma máquina remota. Em outra rede, provisionar TLS no servidor e verificar autoridade e nome no cliente com `sslmode=verify-full` exige que a identidade no certificado corresponda ao nome de conexão. Antes de confiar no transporte, faça a contraprova de uma conexão com nome incompatível em ambiente de teste. Aceitar qualquer certificado trocaria parte da garantia de identidade por conveniência. Veja [conexões TLS do libpq](https://www.postgresql.org/docs/18/libpq-ssl.html).

## Versões e fontes

PostgreSQL 18.7 Alpine no primário e na réplica. A bancada usou dois processos com volumes distintos e o mesmo computador físico. Consulta em 18/12/2026. [streaming](https://www.postgresql.org/docs/18/warm-standby.html) · [cópia de base](https://www.postgresql.org/docs/18/app-pgbasebackup.html) · [controle da recuperação](https://www.postgresql.org/docs/18/functions-admin.html) · [estatísticas](https://www.postgresql.org/docs/18/monitoring-stats.html).

## Sua vez

A decisão é servir o painel de estoque e a confirmação de envio da oficina pela cópia. Diga qual leitura pode ficar alguns segundos atrasada e qual precisa enxergar a última escrita. Acrescente `replica) exec bash ops/replica "$@" ;;` ao caderno e à ajuda.

### Depois da tentativa

Aceite atraso apenas quando o uso tolera uma informação antiga. A confirmação que pode provocar uma segunda ordem de serviço precisa de evidência do pedido original. Comprove separadamente o atraso, a convergência e o retorno da amostra pelo dump. Sucesso em apenas uma dessas provas não cobre as demais.

[Baixar todos os arquivos do Travessa](arquivos/travessa.tar.gz) · [Voltar ao sumário](Sum%C3%A1rio.md)
