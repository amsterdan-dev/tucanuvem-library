# 5. Dois bancos e quatro papéis

A oficina quer impedir que um erro na lista de tarefas altere o catálogo. Dar nomes diferentes às tabelas só ajuda quem escreve SQL certo. Precisamos de uma barreira que recuse a operação mesmo quando o código envia a consulta errada.

## De quem é a tabela?

Uma instância de PostgreSQL administra um conjunto de bancos chamado *cluster* na documentação. Aqui há um processo servidor, um volume e administração compartilhada. A conexão escolhe um banco ao abrir. Dentro dele um *schema* dá um espaço de nomes para os objetos. `patio.itens` significa a tabela `itens` no schema `patio` do banco da sessão.

Um *role* é uma identidade que pode receber privilégios. `LOGIN` permite autenticação. Um proprietário pode alterar e remover o objeto mesmo que a aplicação nunca precise dessas capacidades. Os quatro papéis abaixo são nossos. `postgres` continua sendo a conta administrativa e fica fora do código da API.

![Cada aplicação usa só seu banco. A migração assume o papel de dono do banco correspondente.](imagens/desenho-05.png)

Acompanhe `db/papeis.sql`. Os donos têm `NOLOGIN`. O administrador cria bancos em nome deles. `PUBLIC` representa todos os papéis, inclusive os criados depois. Conceder `CONNECT` só à conta certa não basta se a conta errada já o herda de `PUBLIC`. Por isso o script retira os privilégios gerais e devolve o acesso explicitamente. Ele também restringe bancos administrativos. Use apenas numa instância nova e dedicada.

## Instale a primeira versão no servidor

A bancada já fez este passo. Na VM, confirme que `db` está saudável. O primeiro arquivo **só roda uma vez**. `CREATE DATABASE` não cabe numa transação comum. Se ele falhar no meio, pare e confronte `\du` e `\l` no psql com o arquivo antes de completar as operações ausentes. Nunca apague um banco para fazer o script passar.

```bash
# R, banco novo do capítulo 3
docker compose exec -T db psql -X -v ON_ERROR_STOP=1 -U postgres < db/papeis.sql
docker compose exec -T db psql -X -U postgres -d tarefas -v ON_ERROR_STOP=1 \
  -v dono=dono_tarefas -v usuario=app_tarefas < db/01.sql
./m migrar catalogo 01
docker compose exec -T db psql -X -U postgres -d tarefas < db/diagnostico.sql
```

`-T` permite alimentar o processo sem terminal interativo. `-X` ignora preferências locais e `ON_ERROR_STOP` impede que o cliente continue após um erro. `scripts/migrar` fixa a lista de bancos e versões e entrega os parâmetros ao psql. Dentro da transação, `SET LOCAL ROLE` faz com que o proprietário correto crie o schema e as tabelas. A sessão privilegiada é curta. Execute somente SQL revisado e confiável.

`categorias.nome` é único. Duas pessoas podem enviar “Barro” ao mesmo tempo. A API usa `INSERT ... ON CONFLICT ... DO UPDATE ... RETURNING id` e insere o item na mesma instrução. O conflito devolve o ID existente sem uma janela entre procurar e criar. Essa escolha cobra uma atualização mesmo quando o nome continua igual. Ela pode produzir versões mortas e espera sob muita disputa. Eis por que concedemos `UPDATE(nome)` em categorias e somente `UPDATE(arquivo)` nos itens. Não há exclusão no produto.

## Prove a fronteira com a identidade certa

```bash
# A, na bancada de estudo
docker exec -i "patio-${PATIO_LAB:?}-db" psql -X -U postgres -d tarefas -c '\dp patio.*'
docker exec "patio-${PATIO_LAB:?}-db" sh -ec '
  export PGPASSWORD="$(cat /run/secrets/tarefas)"
  psql -h 127.0.0.1 -X -U app_tarefas -d catalogo -c "SELECT 1"
'
bash laboratorio/lab testar
```

O segundo comando deve falhar por permissão no banco, não por nome inválido ou senha incorreta. `-h` força TCP. O valor fica no processo descartável do teste, visível a administradores do contêiner. Não registre variáveis de ambiente nem use rastreamento de shell. O teste completo começa com leitura válida e exige duas negativas por identidade, conexão ao vizinho e criação de tabela no próprio schema. Esse segundo tipo de operação é DDL, linguagem de definição de dados. Se a conexão indevida funcionar, suspenda o app, investigue privilégios herdados e corrija os papéis. Revogar acesso para novas conexões não encerra sessões já existentes.

### A senha de Tarefas apareceu em um registro. O que está em risco?

Comece pelo que a aplicação precisa fazer. Listar as peças exige `SELECT`. Registrar a entrega de uma peça exige `INSERT`. Substituir um pequeno anexo exige alterar **uma coluna**. Nada nessa lista requer apagar todas as peças ou conceder permissões. Em `db/01.sql` a permissão é `UPDATE(arquivo)`. Conceder `UPDATE` na tabela inteira hoje também liberaria alterações nas colunas que vierem amanhã.

Faça uma previsão para os quatro campos abaixo usando as [funções de consulta de privilégios](https://www.postgresql.org/docs/18/functions-info.html). O teste consulta os direitos do papel pelo nome. Por isso pode rodar com o administrador da bancada sem fingir que ele sofre as mesmas restrições.

```bash
# A, bancada de estudo do capítulo 3
docker exec -i "patio-${PATIO_LAB:?}-db" psql -X -U postgres -d tarefas -v ON_ERROR_STOP=1 <<'SQL'
SELECT has_database_privilege('app_tarefas','catalogo','CONNECT') AS vizinho,
       has_table_privilege('app_tarefas','patio.itens','SELECT') AS ler,
       has_column_privilege('app_tarefas','patio.itens','arquivo','UPDATE') AS anexo,
       has_column_privilege('app_tarefas','patio.itens','nome','UPDATE') AS renomear;
SQL
```

Espere `f | t | t | f`. Se o quarto campo vier verdadeiro, examine tanto concessões à tabela como as herdadas de outros papéis. Retirar apenas o direito na coluna não cancela um direito mais amplo. Se o primeiro vier verdadeiro, examine `PUBLIC`. Combine essa consulta sobre autorização com a tentativa de login real da seção anterior. Saber que o papel tem direito a ler ainda não demonstra que a senha, a rede e o banco escolhido estão corretos.

O resultado também revela o limite da defesa. Quem tem a identidade de Tarefas e alcança o banco pode ler seus registros, inserir lixo ou trocar anexos. Restrinja a entrada, suspenda a origem do vazamento, troque a senha e trate as conexões já abertas. Uma conexão autenticada ontem não apresenta a senha de novo a cada consulta. Procure alterações durante a janela de exposição e confira uma amostra contra uma cópia anterior. A separação reduz o dano ao Catálogo, mas as duas aplicações ainda dividem disco e administrador.

## Por que 60 conexões podem acabar

Abrir uma conexão exige autenticação e recursos no servidor. Em `api/Program.cs` um `NpgsqlDataSource` por processo mantém um *pool*, estoque de conexões reutilizáveis. Ao liberar um comando e seu leitor devolvemos a conexão. Uma sessão `idle` do banco pode estar disponível no pool. `idle in transaction` significa outra coisa, uma transação aberta que parou de executar e pode segurar bloqueios.

Cada API solicita no máximo oito conexões. Duas APIs dão teto nominal de 16. Cada login admite 12, a instância do servidor admite 60, incluindo reservas administrativas. Se duplicar réplicas de Tarefas, 2 × 8 já excede 12 para esse login. Esperar vaga no pool também causa lentidão quando o banco tem espaço. A bancada usa os padrões do servidor de teste, portanto confirme `SHOW max_connections` antes de extrapolar.

Em cada janela, volte à raiz de `patio` e repita o `export PATIO_LAB=estudo` da aula 3 ou a linha completa impressa pela etapa independente. Confirme o nome com `printenv PATIO_LAB` e os processos com `docker ps --filter "label=tucanuvem.patio=${PATIO_LAB:?}"`. Uma variável criada sem `export` numa janela nova pode valer no Bash e faltar ao script, que então usa `estudo`.

```bash
# A, compare a forma completa e o atalho para a mesma leitura
docker exec -i "patio-${PATIO_LAB:?}-db" psql -X -v ON_ERROR_STOP=1 -U postgres -d tarefas < db/diagnostico.sql
./m lab sql -d tarefas < db/diagnostico.sql
bash laboratorio/bloqueio
```

Leia o script antes de rodar. Somente na bancada ele abre uma transação que adquire `ACCESS EXCLUSIVE` sobre `patio.itens`, espera 14 segundos e executa `ROLLBACK`. Em paralelo solicita prontidão. Um segundo depois, o contêiner do cliente talvez ainda esteja iniciando. Uma consulta única poderia trazer uma lista vazia mesmo com o 503 logo em seguida. Por isso o fiscal repete a leitura por até cem tentativas dentro do contêiner do banco. Ele exige uma sessão de Tarefas em espera e confirma por `pg_blocking_pids` e `pg_locks` que o responsável tem a trava exclusiva daquela tabela. A linha da prova traz o PID da vítima, `Lock` e o PID do responsável. Na revisão observamos uma espera `Lock`, um PID bloqueador, 503 durante a espera e 200 depois. Os números dos processos mudam. `./m bloqueio` repete a experiência.

Acrescente ao `case` de estudo `bloqueio) exec bash laboratorio/bloqueio "$@" ;;` e `migrar) exec bash scripts/migrar "$@" ;;`. Atualize o `help` com `bloqueio`, `migrar` e `lab sql`. Para ver o SQL administrativo de diagnóstico, `./caderno/m lab sql -d tarefas < db/diagnostico.sql` preserva tanto os argumentos quanto a entrada redirecionada.

O papel da aplicação tem `statement_timeout` de 3,5 segundos. O cliente admite quatro segundos por comando e três para obter conexão. A espera no servidor expira primeiro neste ensaio. A API devolve 503 ao capturar a exceção do Npgsql. Isso não garante o mesmo resultado quando o cliente abandona antes. Aumentar o pool multiplicaria os pedidos presos à mesma trava. Em operação, localize a transação responsável, combine o encerramento com seu dono e confirme a recuperação. Não encerre processos pelo tempo de existência apenas.

## Quando criar um índice

```bash
# A, admin somente na base descartável
./m lab sql -d tarefas -c 'EXPLAIN (ANALYZE, BUFFERS) SELECT id, nome FROM patio.itens WHERE categoria=1 ORDER BY id DESC LIMIT 100'
./m lab sql -d tarefas -c 'SHOW max_connections'
```

`ANALYZE` executa a instrução. Restrinja o exercício a essa leitura. Compare estimativa e linhas reais, blocos acessados e linhas removidas pelo filtro. Em uma tabela minúscula varrer a página inteira pode custar menos que percorrer outro índice. Para milhares de itens filtrados quase sempre por categoria, teste na cópia representativa um índice em `(categoria, id DESC)` e compare o mesmo plano e a latência das escritas. A tela atual lista os 100 mais recentes sem esse filtro. Um índice extra ocuparia disco e trabalho a cada inserção.

O PostgreSQL conserva versões antigas para leitores simultâneos. O autovacuum recupera espaço reutilizável e o autoanalyze atualiza estatísticas. Observe `n_dead_tup`, `last_autovacuum`, `last_autoanalyze` e o tamanho por banco no diagnóstico. Uma estimativa alta persistente junto com uma transação antiga pede investigação. Espaço reaproveitável dentro da tabela não volta necessariamente ao `df`.

## Trocar senha, esquema ou motor

Na troca de senha planeje uma pausa de um app. Em R, após a instalação do capítulo 6, use `./m app tarefas stop`. Gere uma senha nova em um gerenciador. Abra `docker compose exec db psql -X -U postgres -d tarefas` e use `\password app_tarefas` no psql, que solicita o valor sem mostrá-lo. Saia com `\q`. Substitua só a linha de `.segredos/tarefas` usando editor protegido sem histórico ou backup automático, preserve diretório 700 e arquivo 444. Recrie `db` em janela própria se o bind montado ainda apontar para o arquivo antigo. A conta já mudou no PostgreSQL, que não relê a senha de inicialização em cada boot. Use `./m app tarefas up -d --force-recreate --wait`, confira leitura e escrita novas e atualize a cópia externa. Se falhar, reconcilie os dois lados pelo administrador. Mantenha a outra aplicação fora dessa troca.

`db/02.sql` adiciona `origem text NOT NULL DEFAULT 'ateliê'`. A versão anterior seleciona colunas pelo nome e omite a nova na inclusão. O padrão preenche essa ausência. Primeiro expandimos o esquema, depois mudamos os consumidores. Uma remoção espera até expirar o prazo de recuo. Mesmo uma adição rápida exige trava. O `lock_timeout` de dois segundos evita que a migração espere indefinidamente. Se expirar, procure o bloqueador antes de repetir.

Atualizar 18.x dentro da mesma série pede backup testado, leitura das notas, janela e validação. Para uma versão principal nova prepare outro volume, teste extensões e collation, restaure os dumps com ferramentas compatíveis ou ensaie `pg_upgrade`. Cronometre, interrompa escritas na troca final e mantenha o antigo protegido até aceitar o novo. Trocar só a etiqueta da imagem pode entregar ao servidor arquivos de formato incompatível.

## Fontes e versões

Consulta em 18/12/2026. PostgreSQL 18.7 e Npgsql 10.0.4. [Privilégios](https://www.postgresql.org/docs/18/ddl-priv.html), [psql](https://www.postgresql.org/docs/18/app-psql.html), [pool e tempos](https://www.npgsql.org/doc/connection-string-parameters.html), [estatísticas](https://www.postgresql.org/docs/18/monitoring-stats.html), [bloqueios](https://www.postgresql.org/docs/18/explicit-locking.html), [EXPLAIN](https://www.postgresql.org/docs/18/sql-explain.html), [autovacuum](https://www.postgresql.org/docs/18/routine-vacuuming.html) e [atualização](https://www.postgresql.org/docs/18/upgrading.html).

## Sua vez

Repita o bloqueio enquanto outra janela executa `./m lab sql -d tarefas < db/diagnostico.sql` em A. Identifique vítima e responsável. Explique por que a página pode estar lenta com CPU livre.

### Depois da tentativa

O PID da vítima deve apontar para o dono da trava. A trava dura cerca de 14 segundos. A consulta da aplicação pode desistir bem antes. O `statement_timeout` configurado em `db/papeis.sql` limita cada comando da aplicação a 3,5 segundos. Uma vez cancelada a consulta, a vítima deixa de esperar, mesmo que a trava continue ativa. A prontidão volta após o fim do bloqueio. Deixe a segunda janela preparada, acompanhe a linha `vítima|espera|responsável` impressa pelo roteiro e repita se precisar. Um resultado vazio depois do incidente diz pouco sobre o momento da espera. Quando aparecer `depois=200`, faça uma nova consulta com `./m lab sql -d tarefas < db/diagnostico.sql`. Verifique que a mesma dupla já não aparece à espera.

[Baixar os exemplos do Pátio](arquivos/patio.tar.gz) · [Voltar ao sumário](Sum%C3%A1rio.md)
