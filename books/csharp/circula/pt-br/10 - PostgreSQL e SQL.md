# 10. PostgreSQL e as garantias do SQL

O balcão fechou para o almoço. Quando a equipe voltou, o Circula já não encontrava uma ficha que existia de manhã. Antes de culpar a tela, faça uma lista do que se perdeu quando o processo parou. Vamos dar às fichas um lugar que sobreviva ao encerramento do programa.

## Mapa do capítulo

- Subir um PostgreSQL 18 local e inspecionar o banco com `psql`.
- Distinguir chaves primárias, estrangeiras e índices únicos.
- Fazer o banco arbitrar retiradas concorrentes.

## Onde mora o estado compartilhado

O lock do catálogo em memória garante exclusão só no processo dono daquele dicionário. Se abrirmos dois processos, cada um vê uma coleção diferente. Um banco relacional fornece persistência e coordenação entre conexões. Ele conhece as tabelas e as restrições, então pode rejeitar um estado inválido independentemente de qual instância tentou gravá-lo.

Pare a API e saia de A e B com `exit`. O próximo serviço vai entrar na mesma rede de `dev`. Substitua o arquivo na raiz, mantendo o serviço de desenvolvimento e seu volume. A conexão passa a ser fornecida pelo Compose. Se já configurou seu `.env`, mantenha o arquivo. As credenciais fixas servem só para o exercício local.

**Arquivo `compose.yaml`**

```yaml
name: circula
services:
  dev:
    build: ./dev
    init: true
    environment:
      ASPNETCORE_ENVIRONMENT: Development
      ConnectionStrings__Circula: "Host=postgres;Database=circula;Username=circula;Password=circula_local"
    user: "${DEV_UID:-1000}:${DEV_GID:-1000}"
    volumes:
      - .:/work
      - dev-home:/state
    ports:
      - "127.0.0.1:${CIRCULA_HTTP_PORT:-5086}:5086"

  postgres:
    image: postgres:18.7-alpine
    environment:
      POSTGRES_DB: circula
      POSTGRES_USER: circula
      POSTGRES_PASSWORD: circula_local
    volumes:
      - circula-data:/var/lib/postgresql
    healthcheck:
      test: ["CMD-SHELL", "pg_isready -h 127.0.0.1 -U circula -d circula"]
      interval: 2s
      timeout: 2s
      retries: 20

volumes:
  dev-home:
  circula-data:
```

```bash
# Máquina
docker compose up -d --wait dev postgres
docker compose exec -T postgres psql -U circula -d circula -c 'SHOW server_version;'
```

Espere a versão 18.7. O Compose pode recriar `dev` para aplicar a configuração. Nas próximas sessões, a API alcança o servidor em `postgres:5432`. A porta do banco fica dentro da rede Compose. O cliente `psql` vem na imagem do PostgreSQL. Os comandos Docker deste capítulo rodam na máquina. A opção `-T` desativa o terminal interativo para enviar SQL por entrada padrão.

[Redes no Compose](https://docs.docker.com/compose/how-tos/networking/)

O volume persiste após `docker compose down`. A imagem de PostgreSQL 18 organiza os dados em um caminho versionado sob `/var/lib/postgresql`. O health check verifica se o servidor aceita conexões. Outras partes precisam ter suas próprias verificações, como a existência das tabelas.

## O banco já aceita conexões?

Ao incluir `postgres` em `compose.yaml`, a próxima chamada a `./m up` passa a iniciar também o banco. O atalho já executa `docker compose up -d --build --wait`. Para investigar a inicialização sem abrir uma sessão SQL, consulte as últimas linhas do serviço.

```bash
# Máquina
docker compose logs --tail 10 postgres
```

Procure `ready to accept connections`. Esse registro informa o que aconteceu na partida. O `SHOW server_version` que acabamos de executar testa uma conexão agora. Guarde o prefixo para variar a quantidade de linhas e o serviço.

**Acrescente em `m`**

```sh
    logs)   docker compose logs "$@" ;;
```

**Ajuda de `m`**

```text
  logs [opções] [serviço] Consultar os logs do Compose
```

Compare `./m logs --tail 10 postgres` com o comando completo. Os logs da API iniciada por `exec` continuam no terminal A, pois o processo principal de `dev` é `sleep infinity`.

## Experimento descartável

O servidor aceitou a conexão. Já existe uma tabela de livros? Em um volume novo, experimente `docker compose exec -T postgres psql -U circula -d circula -c '\dt'`. A lista de tabelas da aplicação ainda está vazia. Vamos criar o esquema permanente com as migrations no capítulo 11.

Execute o SQL em uma sessão de laboratório com tabelas temporárias. Aqui o livro representa uma cópia física. `returned_at IS NULL` significa que o registro representa uma retirada ainda ativa.

```bash
# Máquina
docker compose exec -T postgres psql -v ON_ERROR_STOP=1 -U circula -d circula <<'SQL'
BEGIN;
CREATE TEMP TABLE demo_books (id integer PRIMARY KEY, title text NOT NULL);
CREATE TEMP TABLE demo_loans (
    id integer PRIMARY KEY,
    book_id integer NOT NULL REFERENCES demo_books(id),
    returned_at timestamptz
);
CREATE UNIQUE INDEX demo_one_active ON demo_loans (book_id) WHERE returned_at IS NULL;

INSERT INTO demo_books VALUES (1, 'O mapa da lua');
DO $$
BEGIN
    INSERT INTO demo_loans (id, book_id) VALUES (9, 999);
EXCEPTION WHEN foreign_key_violation THEN
    RAISE NOTICE 'O exemplar 999 não existe.';
END $$;
INSERT INTO demo_loans (id, book_id) VALUES (10, 1);
INSERT INTO demo_loans (id, book_id) VALUES (11, 1) ON CONFLICT DO NOTHING;
SELECT id, book_id, returned_at FROM demo_loans;

UPDATE demo_loans SET returned_at = CURRENT_TIMESTAMP WHERE id = 10;
INSERT INTO demo_loans (id, book_id) VALUES (12, 1);
SELECT id, book_id, returned_at FROM demo_loans ORDER BY id;
ROLLBACK;
SQL
```

Leia a saída em três momentos. O aviso sobre `999` testa se existe um exemplar. A primeira consulta exibe só `10` e a segunda exibe `10` devolvido e `12` ativo. A cada consulta, conte as linhas cujo horário de devolução está vazio. Quantas ficaram ativas para o exemplar 1?

A inserção de `11` informa `INSERT 0 0`. A consulta final contém os IDs `10` e `12`. `PRIMARY KEY` dá identidade a cada linha, `REFERENCES` protege a relação e o índice parcial mantém a unicidade somente para empréstimos ativos. A devolução conserva a linha, mas tira a entrada do índice parcial. O rollback descarta todo o experimento.

Com duas transações, a segunda inserção no mesmo índice pode aguardar a primeira. Se a primeira confirmar, a outra recebe uma violação de unicidade. Se a primeira fizer rollback, a outra pode prosseguir. Uma leitura de disponibilidade anterior ao INSERT serve para informar uma interface, mas outra requisição ainda pode confirmar no intervalo. A restrição é o ponto que decide atomicamente. No exemplo SQL `ON CONFLICT DO NOTHING` facilita observar o efeito sem abortar a transação. O adaptador da API vai reconhecer especificamente o índice de empréstimo ativo.

## O que sobrevive ao container?

Crie uma pequena área descartável no banco de desenvolvimento, derrube os containers preservando o volume e suba o banco novamente. Faça isso antes de iniciar a API. Se uma ficha com o número 42 já estiver em uma área de outro exercício, ela precisa continuar lá. Por isso o primeiro comando exige um nome livre. Cole o bloco inteiro, incluindo os parênteses.

```bash
# Máquina
(
set -e
docker compose exec -T postgres psql -v ON_ERROR_STOP=1 --single-transaction -U circula -d circula \
  -c 'CREATE SCHEMA laboratorio_persistencia' \
  -c 'CREATE TABLE laboratorio_persistencia.exemplares (id integer PRIMARY KEY)' \
  -c 'INSERT INTO laboratorio_persistencia.exemplares VALUES (1)' < /dev/null
docker compose down
docker compose up -d --wait dev postgres
docker compose exec -T postgres psql -v ON_ERROR_STOP=1 -U circula -d circula \
  -c 'SELECT id FROM laboratorio_persistencia.exemplares' \
  -c 'DROP TABLE laboratorio_persistencia.exemplares' \
  -c 'DROP SCHEMA laboratorio_persistencia' < /dev/null
)
```

**Por que há duas proteções?** Se o nome já existir, `ON_ERROR_STOP` faz o [cliente psql](https://www.postgresql.org/docs/18/app-psql.html) parar com erro. O terminal ainda poderia executar os próximos comandos, inclusive a limpeza. Os parênteses abrem um ambiente separado do Bash. Nesse grupo, [`set -e`](https://www.gnu.org/software/bash/manual/html_node/The-Set-Builtin.html) interrompe a sequência no primeiro comando que falhar. A opção `--single-transaction` reúne a criação e a inserção numa transação. Se a inserção falhar, o grupo não deixa uma área pela metade.

Se o nome estiver ocupado, pare e identifique a origem. Para uma nova tentativa, escolha um nome livre e troque todas as ocorrências de `laboratorio_persistencia` no bloco. Se a interrupção vier depois da criação, confira primeiro o projeto, o volume e os dados que ficaram. Evite executar o trecho de limpeza isoladamente.

Em uma rodada bem-sucedida, o `SELECT` ainda encontra o ID `1`. Aquele registro foi gravado em uma tabela comum e está no volume. Já as tabelas temporárias do primeiro experimento eram da sessão de SQL e foram descartadas. Para repetir o teste, use o mesmo projeto Compose e o mesmo volume. Mudar a pasta ou o nome do projeto pode levar a outro volume.

[Índices parciais no PostgreSQL 18](https://www.postgresql.org/docs/18/indexes-partial.html) · [Imagem Docker do PostgreSQL](https://hub.docker.com/_/postgres)
