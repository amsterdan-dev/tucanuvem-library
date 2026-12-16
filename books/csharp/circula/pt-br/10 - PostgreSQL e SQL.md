# 10. PostgreSQL e as garantias do SQL

## Mapa do capítulo

- Subir um PostgreSQL 18 local e inspecionar o banco com `psql`.
- Distinguir chaves primárias, estrangeiras e índices únicos.
- Fazer o banco arbitrar retiradas concorrentes.

## Onde mora o estado compartilhado

O lock do catálogo em memória garante exclusão só no processo dono daquele dicionário. Se abrirmos dois processos, cada um vê uma coleção diferente. Um banco relacional fornece persistência e coordenação entre conexões. Ele conhece as tabelas e as restrições, então pode rejeitar um estado inválido independentemente de qual instância tentou gravá-lo.

Instale Docker com o plugin Compose. Os exemplos usam uma senha de laboratório e publicam só na interface local. Se a `55432` já estiver ocupada, exporte `CIRCULA_DB_PORT` com outra porta antes de subir o Compose e use a mesma porta nas strings de conexão. Isso também permite iniciar um banco descartável separado para os testes. Use credenciais próprias em qualquer ambiente compartilhado.

**Arquivo `compose.yaml`**

```yaml
services:
  postgres:
    image: postgres:18.7-alpine
    environment:
      POSTGRES_DB: circula
      POSTGRES_USER: circula
      POSTGRES_PASSWORD: circula_local
    ports:
      - "127.0.0.1:${CIRCULA_DB_PORT:-55432}:5432"
    volumes:
      - circula-data:/var/lib/postgresql
    healthcheck:
      test: ["CMD-SHELL", "pg_isready -h 127.0.0.1 -U circula -d circula"]
      interval: 2s
      timeout: 2s
      retries: 20

volumes:
  circula-data:
```

```bash
docker compose up -d --wait
docker compose exec -T postgres psql -U circula -d circula -c 'SHOW server_version;' < /dev/null
```

O container executa o servidor na porta interna `5432`, e o Docker expõe a porta `55432` na máquina. O volume persiste após `docker compose down`. A imagem de PostgreSQL 18 organiza os dados em um caminho versionado sob `/var/lib/postgresql`. O health check verifica se o servidor aceita conexões. Outras partes precisam ter suas próprias verificações, como a existência das tabelas.

## Experimento descartável

Execute o SQL em uma sessão de laboratório com tabelas temporárias. Aqui o livro representa uma cópia física. `returned_at IS NULL` significa que o registro representa uma retirada ainda ativa.

```bash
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

A inserção de `11` informa `INSERT 0 0`. A consulta final contém os IDs `10` e `12`. `PRIMARY KEY` dá identidade a cada linha, `REFERENCES` protege a relação e o índice parcial mantém a unicidade somente para empréstimos ativos. A devolução conserva a linha, mas tira a entrada do índice parcial. O rollback descarta todo o experimento.

Com duas transações, a segunda inserção no mesmo índice pode aguardar a primeira. Se a primeira confirmar, a outra recebe uma violação de unicidade. Se a primeira fizer rollback, a outra pode prosseguir. Uma leitura de disponibilidade anterior ao INSERT serve para informar uma interface, mas outra requisição ainda pode confirmar no intervalo. A restrição é o ponto que decide atomicamente. No exemplo SQL `ON CONFLICT DO NOTHING` facilita observar o efeito sem abortar a transação. O adaptador da API vai reconhecer especificamente o índice de empréstimo ativo.

## O que sobrevive ao container?

Crie uma pequena área descartável no banco de desenvolvimento, derrube os containers preservando o volume e suba o banco novamente. Faça isso antes de iniciar a API.

```bash
docker compose exec -T postgres psql -v ON_ERROR_STOP=1 -U circula -d circula \
  -c 'CREATE SCHEMA laboratorio_persistencia' \
  -c 'CREATE TABLE laboratorio_persistencia.exemplares (id integer PRIMARY KEY)' \
  -c 'INSERT INTO laboratorio_persistencia.exemplares VALUES (1)' < /dev/null
docker compose down
docker compose up -d --wait
docker compose exec -T postgres psql -v ON_ERROR_STOP=1 -U circula -d circula \
  -c 'SELECT id FROM laboratorio_persistencia.exemplares' \
  -c 'DROP TABLE laboratorio_persistencia.exemplares' \
  -c 'DROP SCHEMA laboratorio_persistencia' < /dev/null
```

O `SELECT` ainda encontra o ID `1`. Aquele registro foi gravado em uma tabela comum e está no volume. Já as tabelas temporárias do primeiro experimento eram da sessão de SQL e foram descartadas. A mensagem sobre o exemplar `999` mostra outra garantia. Uma chave de empréstimo nova ainda precisa apontar para um exemplar existente. O bloco `DO` trata especificamente essa violação para que o laboratório possa continuar.

[Índices parciais no PostgreSQL 18](https://www.postgresql.org/docs/18/indexes-partial.html) · [Imagem Docker do PostgreSQL](https://hub.docker.com/_/postgres)
