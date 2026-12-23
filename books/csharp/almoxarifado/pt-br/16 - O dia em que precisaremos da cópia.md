# 16. O dia em que precisaremos da cópia

O disco da bancada ainda funciona. É a melhor hora para descobrir se a cópia serve.

Lia separa dois comprovantes. Mauro anota o saldo de uma peça e sua prateleira. Se amanhã eles receberem um banco restaurado com o mesmo número de peças e o mesmo saldo total, poderão voltar a atender?

**Tente enganar essa conferência.** Mova uma unidade de uma peça para outra. O total continua certo. Troque duas etiquetas. A contagem também. Nosso último teste vai precisar de mais evidências.

## Escreva o critério de recuperação antes de gerar a cópia

Vamos conferir os dados das peças, os comprovantes e as seis migrations. Depois vamos cadastrar uma peça e uma retirada no destino e desfazer essas escritas. Queremos descobrir até um problema que só apareça ao pedir o próximo identificador.

Pare a API, o `watch` e qualquer outra escrita de estudo. O `pg_dump` produz uma visão consistente do banco enquanto ele trabalha, mas nossa comparação independente consulta a origem antes da cópia. Uma escrita entre essas ações pode criar uma diferença legítima. Use apenas os dados fictícios da bancada.

```bash
# Máquina
./m up
./m sql -c 'SELECT "MigrationId" FROM "__EFMigrationsHistory" ORDER BY 1;'
./m sql -c 'SELECT count(*),sum(balance) FROM parts;'
./m sql -c 'SELECT count(*),sum(quantity) FROM withdrawals;'
```

A lista termina em `LocalObrigatorio`. Anote os totais locais, que dependem de quantas vezes você executou cada experiência.

## Faça a viagem de ida e volta

O cliente de cópia já está na imagem do PostgreSQL. Vamos entregar o roteiro ao shell desse serviço. O arquivo de cópia fica em uma pasta temporária dentro do container e será removido no fim. **Este ensaio não guarda um backup para amanhã.**

**Arquivo `scripts/restaurar.sh`**

```sh
#!/bin/sh
set -eu
umask 077
dir=$(mktemp -d)
copy="ensaio_$(tr -d '-' </proc/sys/kernel/random/uuid)"
created=no
finish() {
    if [ "$created" = yes ]; then dropdb -U estoque "$copy"; fi
    rm -r -- "$dir"
}
trap finish 0
query() {
    psql -X -v ON_ERROR_STOP=1 -U estoque -d "$1" -At -c "$2"
}
extract() {
    query "$1" 'COPY (SELECT id,code,balance,shelf FROM parts ORDER BY id) TO STDOUT' > "$dir/$2.p"
    query "$1" 'COPY (SELECT id,part_id,quantity,operation FROM withdrawals ORDER BY id) TO STDOUT' > "$dir/$2.w"
    query "$1" 'COPY (SELECT * FROM "__EFMigrationsHistory" ORDER BY 1) TO STDOUT' > "$dir/$2.m"
}
extract estoque original
pg_dump -U estoque -d estoque -Fc -f "$dir/base.dump"
pg_restore --list "$dir/base.dump" > "$dir/indice"
grep -q 'TABLE DATA public parts ' "$dir/indice"
createdb -U estoque -T template0 "$copy"
created=yes
pg_restore -U estoque --single-transaction --exit-on-error -d "$copy" "$dir/base.dump"
extract "$copy" restaurado
for suffix in p w m; do
    cmp "$dir/original.$suffix" "$dir/restaurado.$suffix"
done
query "$copy" 'SELECT count(*),coalesce(sum(balance),0) FROM parts'
query "$copy" 'SELECT count(*),coalesce(sum(quantity),0) FROM withdrawals'
test "$(query "$copy" 'SELECT count(*) FROM "__EFMigrationsHistory"')" -eq 6

query "$copy" "BEGIN;
INSERT INTO parts(code,balance) VALUES ('R-'||gen_random_uuid(),1);
INSERT INTO withdrawals(part_id,quantity,operation)
VALUES (currval(pg_get_serial_sequence('parts','id')),1,gen_random_uuid());
UPDATE parts SET balance=balance-1
WHERE id=currval(pg_get_serial_sequence('parts','id'));
DO \$prova\$
DECLARE
    violated text;
BEGIN
    BEGIN
        INSERT INTO withdrawals(part_id,quantity,operation)
        SELECT part_id,quantity,operation FROM withdrawals
        WHERE part_id=currval(pg_get_serial_sequence('parts','id'));
        RAISE EXCEPTION 'A cópia não recusou a operação repetida.';
    EXCEPTION WHEN unique_violation THEN
        GET STACKED DIAGNOSTICS violated = CONSTRAINT_NAME;
        IF violated IS DISTINCT FROM 'ux_operation' THEN
            RAISE;
        END IF;
    END;
    IF NOT EXISTS (
        SELECT 1 FROM parts p JOIN withdrawals w ON w.part_id=p.id
        WHERE p.id=currval(pg_get_serial_sequence('parts','id'))
          AND p.balance=0 AND p.shelf='PENDENTE'
        GROUP BY p.id HAVING count(*)=1 AND sum(w.quantity)=1
    ) THEN
        RAISE EXCEPTION 'Confira o saldo, a prateleira e a saída na cópia.';
    END IF;
END
\$prova\$;
ROLLBACK;" >/dev/null
extract "$copy" depois
cmp "$dir/original.p" "$dir/depois.p"
cmp "$dir/original.w" "$dir/depois.w"
echo 'OK — cópia restaurada, linhas, migrations e escrita conferidas'
```

### A cópia que aceitou o mesmo recibo

Imagine uma restauração que recuperou as tabelas e seus dados, mas perdeu o índice `ux_operation`. Cada comprovante antigo continua lá. A primeira nova baixa funciona. Só ao repetir uma operação descobrimos que a garantia do capítulo 12 desapareceu. Conferir o histórico de migrations não detecta uma alteração feita diretamente no banco depois da última migration.

Por isso a segunda inserção copia peça, quantidade e UUID e deixa o banco gerar outro ID. Se copiássemos o ID também, uma colisão na chave primária poderia nos convencer de que a operação está protegida. O [código 23505 do PostgreSQL 18](https://www.postgresql.org/docs/18/errcodes-appendix.html) indica uma violação de unicidade. O [tratador de exceções](https://www.postgresql.org/docs/18/plpgsql-control-structures.html#PLPGSQL-ERROR-TRAPPING) consulta o nome que acompanha o erro e relança qualquer colisão inesperada com `RAISE`. O bloco interno desfaz sua tentativa. A primeira saída continua visível para a conferência que vem logo depois.

Antes de executar, localize no roteiro os limites que protegem a origem.

1. `extract` usa `COPY` com uma ordenação estável. A comparação considera os valores das colunas da aplicação, inclusive operações e localizações. Não comparamos `xmin`, que pertence à versão física da linha no banco em que ela foi gravada.
2. `pg_dump -Fc` gera um arquivo no formato personalizado. `pg_restore --list` deixa verificar se há uma entrada de dados para `parts` antes de prosseguir. Listar o arquivo é só uma primeira verificação.
3. `createdb` parte de `template0` e cria um destino com nome aleatório. O roteiro só marca o destino para remoção depois de conseguir criá-lo. A restauração usa esse destino e para diante de erros. `--single-transaction` agrupa a restauração em uma transação.
4. `cmp` compara cada extração ordenada com a da origem. Só depois tentamos escrever na cópia. `currval` recupera o identificador gerado na mesma sessão, permitindo cadastrar a retirada da peça recém-inserida.
5. Dentro da transação, `DO` executa um bloco no servidor. Os sinais de dólar aparecem com barra invertida para o shell não tentar expandir uma variável chamada `prova`. A consulta procura a peça que acabamos de cadastrar, com prateleira `PENDENTE` e saldo zero, ligada a uma única saída de uma unidade. Se faltar algo, `RAISE EXCEPTION` interrompe a prova.
6. O `ROLLBACK` desfaz as linhas de teste. A sequência pode avançar. A última comparação confere os dados das duas tabelas e o encerramento descarta apenas a base criada pelo ensaio e os arquivos temporários.

```bash
# Máquina
docker compose exec -T db sh -s < scripts/restaurar.sh
./m sql -c "SELECT datname FROM pg_database WHERE datname LIKE 'ensaio\_%';"
```

`sh -s` recebe o programa pela entrada padrão. Ao contrário da prova de plano, aqui precisamos de vários clientes no mesmo container. Você verá dois pares de valores separados por uma barra vertical. Compare-os com as contagens e somas anteriores. Uma tabela vazia terá soma zero no roteiro por causa do `coalesce`. A mensagem final confirma a comparação e a tentativa de escrita. Na nossa bancada isolada a consulta de limpeza não encontrou bases de ensaio.

**O que a comparação final deixaria escapar?** Em uma cópia do roteiro, retire as duas linhas do `UPDATE` antes de `DO`. Qual resultado você esperaria se comparássemos apenas os dados anteriores ao `BEGIN` e posteriores ao `ROLLBACK`? Execute na bancada descartável. A mensagem que pede a conferência do saldo deve aparecer quando ainda é possível observar a peça. Sem essa leitura intermediária, ambas as extrações coincidiriam mesmo sem o débito. Restaure as duas linhas, repita e exija a mensagem final de sucesso.

**Agora teste a prova de unicidade.** Em uma cópia descartável do roteiro, troque apenas a segunda ocorrência de `part_id,quantity,operation` **dentro de** `DO`, a do `SELECT`, por `part_id,quantity,gen_random_uuid()`. O banco deve aceitar essa operação diferente. A prova, que esperava uma colisão, deve interromper o ensaio com “A cópia não recusou a operação repetida”. Aqui você alterou a entrada de propósito. Em um incidente real, confira tanto o UUID enviado quanto o índice no destino. Restaure o `SELECT` e repita. Esse ensaio verifica a regra da operação e deixa outras restrições para provas próprias.

Consulte a referência do [dump lógico](https://www.postgresql.org/docs/18/backup-dump.html) e as opções de [pg_restore](https://www.postgresql.org/docs/18/app-pgrestore.html) ao adaptar o procedimento. Restaure apenas arquivos de origem confiável. Um arquivo de restauração pode executar comandos no destino.

## Integre a prova à entrega

Inclua a leitura dos planos logo depois da preparação do banco descartável. Deixe a recuperação para depois dos testes HTTP. Assim teremos movimentos, pedidos repetidos e localizações para conferir. Mantenha um atalho separado para fazer a mesma prova com a história acumulada nos capítulos.

**Em `m`, substitua**

```sh
        trial run --rm --build -T -v .:/work:ro dev bash scripts/preparar.sh
        trial up -d --build api
        trial run --rm -T -v .:/work:ro dev bash scripts/http.sh http://api:8080 || {
            status=$?
            trial logs --tail=60 api >&2 || :
            exit "$status"
        }
        ;;
```

**Por**

```sh
        trial run --rm --build -T -v .:/work:ro dev bash scripts/preparar.sh
        trial exec -T db psql -X -v ON_ERROR_STOP=1 -U estoque -d estoque < scripts/plano.sql
        trial up -d --build api
        trial run --rm -T -v .:/work:ro dev bash scripts/http.sh http://api:8080 || {
            status=$?
            trial logs --tail=60 api >&2 || :
            exit "$status"
        }
        trial exec -T db sh -s < scripts/restaurar.sh
        ;;
```

**Em `m`, substitua**

```sh
    coexist) fixed "$@"; compose_exec dev bash scripts/convivencia.sh ;;
    help|-h|--help)
```

**Por**

```sh
    coexist) fixed "$@"; compose_exec dev bash scripts/convivencia.sh ;;
    recover) fixed "$@"; compose_exec db sh -s < scripts/restaurar.sh ;;
    help|-h|--help)
```

**Em `m`, substitua**

```sh
  coexist             Confrontar a API anterior e a atual
HELP
```

**Por**

```sh
  coexist             Confrontar a API anterior e a atual
  recover             Ensaiar a restauração em outra base
HELP
```

```bash
# Máquina
./m help
./m recover && ./m test
echo $?
```

O `&&` impede que um teste bem-sucedido esconda uma falha ao recuperar o banco de estudo. O primeiro ensaio usa esse banco como origem. O segundo cria o projeto Compose do capítulo 7 e faz a prova com a imagem Release e uma instalação nova. Espere código zero. Se uma etapa falhar, investigue a primeira divergência.

| Sinal | Onde procurar |
| --- | --- |
| Mais de uma saída para a última peça | Versão original, condição do débito e transação |
| 101 leituras na projeção | Consulta executada dentro do laço |
| Três respostas e saldo insuficiente para explicá-las | Chave da operação e fronteira da transação |
| A API nova não lê o local da peça criada pela antiga | Ordem de implantação do esquema e das APIs. Na versão 12, o `404` em `/local` é esperado |
| Totais iguais, mas `cmp` falhou | Valores por linha, ordem e escritas durante a coleta |

A prova de convivência ainda é separada. Ela exige o binário do capítulo 12. Se o preservou, termine com uma última passagem pelas duas versões e restaure a história resultante.

```bash
# Máquina
./m coexist && ./m recover && ./m down
```

## Exercício final · Reabra o balcão

A versão 12 recebeu uma retirada e perdeu a resposta. A versão nova está atendendo. O extrato de Lia parece certo, mas o terminal oferece um botão para tentar de novo. A equipe também encontrou uma cópia lógica feita às oito da manhã. Agora são dez. Escreva o que pediria ao operador, que evidência verificaria no banco e quando consideraria usar a cópia.

**Pista opcional.** Divida uma folha em duas colunas. À esquerda, escreva como demonstrar que uma tentativa de retirada já estava registrada. À direita, liste quais operações ainda podem faltar numa cópia das oito. Uma cópia que abre normalmente responde a qual dessas perguntas?

**Uma resposta possível.** Primeiro guardaria a operação, a peça e a quantidade do pedido original. Antes de qualquer novo envio, procuraria em `withdrawals` a linha com aquele UUID em `operation`. Compararia `part_id` e `quantity` com o pedido. Se os dados divergirem, interromperia a entrega para investigar. Se coincidirem, já há um comprovante confirmado. Se a linha faltar, a operação ainda pode estar em curso.

Só reapresentaria a mesma intenção em `/pedidos` se ainda fosse para concluir a retirada. Esse POST pode fazer o primeiro débito. Receber `200` depois de repetir não prova que a saída existia antes da repetição. Compararia o comprovante, o histórico e o saldo. A prova com as duas versões mostra por que trocar o servidor não exige trocar a chave. Uma resposta perdida, por si só, não justifica substituir o banco.

Se houver perda real de dados, restauraria a cópia em outro destino e verificaria o que falta desde as oito. O negócio precisa definir a perda de dados tolerável, o **RPO**, e o tempo aceitável para voltar ao serviço, o **RTO**. A cópia isolada das oito não contém as duas horas seguintes. Para recuperar até um instante escolhido, avalie uma cópia física de base e o [arquivamento contínuo dos registros WAL](https://www.postgresql.org/docs/18/continuous-archiving.html).

## O que ficou provado

Começamos com um saldo zero que escondia duas entregas. Agora podemos contar as saídas, reconstruir a intenção de um pedido e conferir o conteúdo de uma cópia. Também sabemos reproduzir a situação em que a consulta certa traz um objeto inesperado e aquela em que uma transação inteira precisa recomeçar.

Tudo isso foi medido em um laboratório local. A base restaurada compartilhou o servidor com a original. Para abrir um serviço real ainda faltam, entre outras decisões, autenticação e autorização de operadores, privilégios mínimos, cópias protegidas fora desse servidor e um ensaio cronometrado em infraestrutura independente. Na próxima revisão, leve o comprovante que justificou cada decisão. No caso do primeiro capítulo, um saldo zero encerrou a contagem cedo demais. Quantas retiradas confirmamos para aquela única peça?
