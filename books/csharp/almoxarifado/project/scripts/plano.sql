BEGIN;
CREATE TEMP TABLE amostra_pecas (id int PRIMARY KEY) ON COMMIT DROP;
CREATE TEMP TABLE amostra_saidas (
    id int PRIMARY KEY, part_id int NOT NULL, quantity int NOT NULL
) ON COMMIT DROP;
INSERT INTO amostra_pecas SELECT generate_series(1, 10000);
INSERT INTO amostra_saidas
SELECT n, 1 + (n - 1) % 10000, 1 + 2 * (n % 2) FROM generate_series(1, 100000) AS s(n);
ANALYZE amostra_pecas;
ANALYZE amostra_saidas;

CREATE TEMP VIEW relatorio AS
SELECT p.id, COALESCE((SELECT sum(w.quantity) FROM amostra_saidas w
                      WHERE w.part_id = p.id), 0) AS total
FROM amostra_pecas p
WHERE p.id > 5000 ORDER BY p.id LIMIT 100;

EXPLAIN (ANALYZE, BUFFERS, TIMING OFF) SELECT * FROM relatorio;
CREATE TEMP TABLE antes AS SELECT * FROM relatorio;
CREATE INDEX ix_amostra ON amostra_saidas(part_id, id);
EXPLAIN (ANALYZE, BUFFERS, TIMING OFF) SELECT * FROM relatorio;
DO $$
BEGIN
    IF (SELECT count(*) FROM relatorio) <> 100
       OR (SELECT sum(total) FROM relatorio) <> 2000
       OR EXISTS (SELECT FROM relatorio WHERE id NOT BETWEEN 5001 AND 5100
                  OR total <> 10 + 20 * (id % 2))
       OR EXISTS (SELECT * FROM antes EXCEPT ALL SELECT * FROM relatorio)
    THEN RAISE EXCEPTION 'O conteúdo mudou';
    END IF;
END $$;
SELECT count(*) AS linhas, sum(total) AS unidades FROM relatorio;
SELECT pg_backend_pid() AS sessao, to_regclass('pg_temp.antes') IS NOT NULL AS presente;
ROLLBACK;
SELECT pg_backend_pid() AS sessao, to_regclass('pg_temp.antes') IS NOT NULL AS presente;
