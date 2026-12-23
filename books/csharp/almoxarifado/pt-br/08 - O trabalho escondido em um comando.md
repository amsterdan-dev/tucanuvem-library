# 8. O trabalho escondido em um comando

Mauro chega com uma notícia boa. O relatório de cem peças agora emite um único comando. Lia abre o relatório na base de um depósito maior, espera e pergunta o que aquele comando está fazendo durante todo esse tempo.

**Faça uma aposta.** Há 100 mil retiradas e só dez interessam a cada peça. Para devolver cem linhas, é possível que o banco examine dez milhões de linhas de retirada? Onde apareceria esse número se o contador do capítulo 6 continuasse em um?

## Volte ao SQL

Parta do fim do capítulo 7, sem a alteração do exercício. Se parou a bancada, volte à raiz do projeto e retome o ambiente. Conserve o volume. Vamos usar o mesmo banco até o fim do livro.

```bash
# Máquina
./m up
./m dotnet tool restore
./m dotnet restore src/Estoque
./m count
./m sql -c '\d withdrawals'
```

Se você já tinha terminado a primeira versão do capítulo 7, confira o `Dockerfile` e o `.dockerignore` daquela etapa antes de seguir. O `Dockerfile` atualizado copia separadamente os arquivos C# da aplicação e das migrations. Isso evita que um `obj` antigo substitua os caminhos dos pacotes na imagem Release.

No SQL emitido por `Report.Query`, localize a soma que menciona a chave da peça da consulta externa. Para uma peça sem retiradas, o relatório ainda precisa mostrar zero. Na descrição da tabela, procure o índice em `part_id` que o EF criou ao mapear a relação. **Deixe esse índice onde está.** Ele já ajuda a responder à pergunta de Lia.

Queremos enxergar o trabalho com e sem um índice adequado. Para controlar o volume e a distribuição, vamos isolar a parte da consulta que soma as retiradas. O ensaio omite o código e o saldo, preserva o filtro pela chave, a ordenação e o limite e usa tabelas temporárias. Não é uma medição da latência da rota.

**Arquivo `scripts/plano.sql`**

```sql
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
```

`generate_series` fornece inteiros consecutivos. O resto da divisão distribui as saídas entre dez mil peças e volta à primeira a cada dez mil linhas. Cada peça recebe dez saídas. Como dez mil é par, `n` e o número da peça têm a mesma paridade. Cada saída vale uma unidade para uma peça par e três para uma ímpar. A peça 5001 deve somar 30 e a 5002 deve somar 10. Há cinquenta pares dessas peças entre 5001 e 5100, num total de **2 mil unidades**. Se a subconsulta esquecer a correlação e somar sempre as saídas da mesma peça, os valores individuais vão denunciar o erro.

Há dois usos de `ANALYZE`. Nos comandos após a carga, o PostgreSQL coleta estatísticas para o planejador. Dentro de `EXPLAIN`, executa a consulta para informar o que ocorreu. Tome cuidado ao usar essa opção com uma escrita. O comando realmente pode modificar dados. Aqui trabalhamos sobre tabelas temporárias e terminamos com `ROLLBACK`.

## Leia de dentro para fora

```bash
# Máquina
docker compose exec -T db psql -X -v ON_ERROR_STOP=1 -U estoque -d estoque < scripts/plano.sql
```

A máquina abre o arquivo. `-T` permite que a entrada do processo seja o SQL redirecionado. O cliente ignora arquivos pessoais de configuração e para no primeiro erro. Os dois planos usam a mesma sessão. `TIMING OFF` evita cronometrar cada nó individualmente, mantendo as contagens.

Comece pela linha que contém `amostra_saidas`. Estes foram os sinais na nossa execução do primeiro plano.

```text
Seq Scan on amostra_saidas w  (actual rows=10.00 loops=100)
  Filter: (part_id = p.id)
  Rows Removed by Filter: 99990
```

Cada varredura devolveu em média dez linhas e descartou 99.990. O nó rodou cem vezes. Multiplique **(10 + 99.990) × 100**. Aqui estão os dez milhões da pergunta inicial. O banco percorreu os mesmos dados repetidamente dentro de um comando. Suba um nível e encontre a soma. Ela entrega um resultado por peça.

No segundo plano apareceu `Bitmap Index Scan` sobre `ix_amostra`. O banco localizou as entradas correspondentes e usou o mapa de posições para visitar as páginas da tabela. Confira a condição do índice. Procuramos pela primeira coluna da chave composta. Ainda não precisamos da segunda para somar.

| No nó superior | Sem o índice da experiência | Com o índice |
| --- | --- | --- |
| Linhas devolvidas | 100 | 100 |
| Acessos a buffers locais | 54.103 acertos | 1.201 acertos e 5 leituras |

Os valores são uma observação da bancada. Um acerto indica que a página já estava no buffer. A mesma página pode ser contada várias vezes. Somar pai e filhos contaria trabalho em duplicidade. Uma leitura também pode ser atendida pelo cache do sistema operacional. Consulte o [guia de leitura do plano](https://www.postgresql.org/docs/18/using-explain.html) para distinguir estimativas de resultados observados.

Se o seu plano for diferente, procure primeiro a cardinalidade, a condição de acesso e o número de repetições. Não trate o nome do nó como critério de aprovação. A prova compara as linhas anteriores com as novas usando `EXCEPT ALL`, confere a quantidade e a soma e termina em `ROLLBACK`.

## Guarde o ensaio

A entrada virá sempre de um arquivo. Por isso o atalho fixa `-T` mesmo quando você está no terminal.

**Em `m`, substitua**

```sh
        ;;
    help|-h|--help)
```

**Por**

```sh
        ;;
    plan) fixed "$@"; compose_exec db psql -X -v ON_ERROR_STOP=1 -U estoque -d estoque < scripts/plano.sql ;;
    help|-h|--help)
```

**Em `m`, substitua**

```sh
  test                Validar num PostgreSQL descartável
HELP
```

**Por**

```sh
  test                Validar num PostgreSQL descartável
  plan                Comparar dois planos na mesma amostra
HELP
```

```bash
# Máquina
./m plan
```

Espere `100` e `2000` e compare as duas linhas que cercam o `ROLLBACK`. O número da sessão deve ser o mesmo. A coluna `presente` muda de `t` para `f`. A função `to_regclass` procura a tabela `antes` no esquema temporário desta sessão e retorna nulo quando não a encontra.

Por que consultar `antes`? Ela foi criada na transação sem `ON COMMIT DROP`. Continuaria disponível na mesma sessão se confirmássemos a criação. A reversão a desfaz. Abrir outro `psql` também esconderia a tabela, mesmo se ela ainda existisse na primeira sessão.

## Exercício · Quanto vale a segunda coluna?

Em uma cópia do arquivo SQL troque `(part_id, id)` por `(part_id)` na criação do índice. Rode o comando por extenso redirecionando a cópia. Se a soma continuar barata, há motivo para pagar pelo índice maior?

**Resposta comentada.** A soma procura todas as saídas de uma peça. O primeiro campo já permite encontrá-las. Manter mais uma coluna ocupa espaço e custa trabalho nas escritas. Para defender o segundo campo precisamos de outra pergunta. Lia quer as duas próximas retiradas daquela peça, em ordem de identificador, sem reler as anteriores. É esse acesso que vamos construir agora.

**A seguir** · [O extrato que cabe em uma página](09%20-%20O%20extrato%20que%20cabe%20em%20uma%20p%C3%A1gina.md)
