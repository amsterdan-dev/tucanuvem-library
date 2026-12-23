# 18. A última etiqueta antes da entrega

Um novo relatório vai mostrar quando a etiqueta foi impressa. A equipe quer acrescentar `printed_at` à tabela antes de distribuir o programa que passará a preenchê-la. Às cinco da tarde talvez alguém peça para voltar à versão anterior. O que pode voltar sem perder informação?

Comece com uma etiqueta já emitida. Registre a chave, o peso e o número. Aplique a mudança, recrie a API e peça a mesma etiqueta de novo. O servidor responder a `/pronto` resolve uma dúvida. Reconhecer a etiqueta anterior resolve outra.

## Separe a volta do programa da volta do esquema

**Arquivo `sql/002-up.sql`**

```sql
BEGIN;
ALTER TABLE labels ADD COLUMN printed_at timestamptz;
COMMIT;
```

A coluna aceita nulo. O programa anterior indica as colunas de inserção e pode continuar funcionando. Voltar o programa pode ser suficiente. Remover a coluna depois de alguém registrar uma impressão perderia um fato.

**Arquivo `sql/002-down.sql`**

```sql
BEGIN;
LOCK TABLE labels IN ACCESS EXCLUSIVE MODE;
DO $$
BEGIN
    IF EXISTS (SELECT 1 FROM labels WHERE printed_at IS NOT NULL) THEN
        RAISE EXCEPTION 'Reversão perderia impressões';
    END IF;
END $$;
ALTER TABLE labels DROP COLUMN printed_at;
COMMIT;
```

A reversão verifica os dados e muda o esquema sob o mesmo [bloqueio](https://www.postgresql.org/docs/18/explicit-locking.html). Sem esse cuidado, uma nova impressão poderia entrar entre a verificação e a remoção. O bloqueio exclusivo pode interromper outras operações. Este laboratório usa uma base vazia criada para o ensaio. Para uma base em uso, avalie duração, espera por bloqueios, cópia de segurança, recuperação e uma migração corretiva.

## Ensaie também a recusa

O primeiro cliente já verifica emissão, repetição, conflito e cotação. A sondagem curta, ou *smoke test*, volta sempre à mesma remessa. `--force-recreate` troca o processo da API sem recriar o banco. Imagine que o servidor reinicie com um depósito vazio em memória. Ele também pode devolver a etiqueta número 1 e a linha antiga pode continuar intacta no banco. Para distinguir esses casos, a primeira tentativa após cada reinício usa 502 g com a mesma chave. A resposta deve ser `409`. Só então repetimos o pedido de 501 g, comparamos os três campos e conferimos a linha no banco.

**Arquivo `scripts/rehearse.sh`**

```bash
#!/usr/bin/env bash
set -euo pipefail
export LAB_PASSWORD=$(docker run --rm --entrypoint cat postgres:18.7-alpine /proc/sys/kernel/random/uuid)
test -n "$LAB_PASSWORD"
trial_id=$(docker run --rm --entrypoint cat mcr.microsoft.com/dotnet/sdk:10.0.405 /proc/sys/kernel/random/uuid)
project="exp-release-${trial_id:?}"
echo "Ensaio $project" >&2
dc() { docker compose -p "$project" -f compose.lab.yaml "$@"; }
sql() { dc exec -T db psql -X -qAt -v ON_ERROR_STOP=1 -U postgres "$@"; }
trap 'dc down --volumes --rmi local' EXIT
dc up -d --wait db
sql < sql/001-up.sql
dc up -d --build api
dc run --rm --build -T client bash /proof/rede.sh http://api:8080
before=$(sql -c 'SELECT request, shipment, grams, number FROM labels')
test -n "$before"
id=$(sql -c 'SELECT shipment FROM labels')
number=$(sql -c 'SELECT number FROM labels')
smoke() {
    dc up -d --force-recreate api
    dc run --rm -T client bash -ec '
        curl -fsS --max-time 2 --retry 15 --retry-all-errors --retry-delay 1 \
            http://api:8080/pronto | jq -e ".service==\"expedicao\""
        url=http://api:8080/etiquetas
        data=$(jq -nc --arg id "$1" "{shipment:\$id,grams:501}")
        conflict=$(jq -c ".grams=502" <<<"$data")
        status=$(curl -sS --max-time 5 -o /tmp/conflict -w "%{http_code}" --json "$conflict" "$url")
        if [[ $status != 409 ]]; then
            echo "A API reiniciada recebeu outro peso e devolveu $status. Esperava 409." >&2
            exit 1
        fi
        status=$(curl -sS --max-time 5 -o /tmp/label -w "%{http_code}" --json "$data" "$url")
        test "$status" = 200
        jq -e --arg id "$1" --argjson n "$2" \
            ".shipment==\$id and .grams==501 and .number==\$n" /tmp/label
    ' -- "$id" "$number"
    test "$(sql -c 'SELECT request, shipment, grams, number FROM labels')" = "$before"
}
sql < sql/002-up.sql
smoke
sql -c 'UPDATE labels SET printed_at=now()'
if report=$(sql < sql/002-down.sql 2>&1); then
    echo 'Reversão indevida' >&2
    exit 1
fi
[[ $report == *'Reversão perderia impressões'* ]]
test "$(sql -c 'SELECT count(printed_at) FROM labels')" = 1
echo 'OK — reversão destrutiva recusada'
# Anule somente a marca sintética desta prova descartável.
sql -c 'UPDATE labels SET printed_at=NULL'
sql < sql/002-down.sql
test "$(sql -c "SELECT count(*) FROM information_schema.columns
    WHERE table_schema='public' AND table_name='labels' AND column_name='printed_at'")" = 0
smoke
sql < sql/002-up.sql
smoke
echo 'OK — ida, volta e reaplicação preservaram a etiqueta'
```

Leia a falha esperada no meio do script. Exigimos a mensagem específica do banco e verificamos que a marca ainda existe. Um erro de conexão não conta como recusa correta. Apagamos apenas a marca fictícia que acabamos de inserir no banco descartável para poder testar também a reversão permitida. Em uma base real com impressões registradas, pare nesse ponto e preserve os dados.

```bash
# Máquina
bash scripts/rehearse.sh
```

O atalho `rehearse` abre outro laboratório pelo Bash da máquina. A execução anterior já removeu o volume descartável. Escolha um dos dois comandos para cada ensaio.

**Em `m`, substitua**

```bash
    load) fixed "$@"; bash scripts/load.sh ;;
    help|-h|--help)
```

**Por**

```bash
    load) fixed "$@"; bash scripts/load.sh ;;
    rehearse) fixed "$@"; bash scripts/rehearse.sh ;;
    help|-h|--help)
```

**Em `m`, substitua**

```bash
  load                Medir repetições em rede isolada
HELP
```

**Por**

```bash
  load                Medir repetições em rede isolada
  rehearse            Ensaiar migração e reversão em banco novo
HELP
```

```bash
# Máquina
./m rehearse
```

Procure as confirmações da recusa e da reaplicação. O ensaio usa o mesmo binário compatível nas três partidas. Uma equipe com dois binários diferentes precisa exercitar ambos durante o período de convivência.

## Monte a rotina de integração contínua

Escolha quando pagar por cada prova. Este é um roteiro para executar localmente e, se a equipe desejar, reproduzir em tarefas separadas de CI. Nenhum comando publica a aplicação. Se uma tarefa começar em uma bancada desligada, execute `./m up` antes de `build`, `test`, `only`, `contract` ou `metrics`. Ao final dessa tarefa, pare a bancada com `./m down`.

| Momento | Comandos na máquina | Decisão |
| --- | --- | --- |
| Durante a edição | `./m up`, `./m only RetryTests`, `./m test` | Investigar primeiro o menor caso que reproduz o erro |
| Ao propor uma mudança | `./m build -warnaserror`, `./m test --no-build --minimum-expected-tests 37`, `./m contract` | Exigir descoberta de testes e acordo com o consumidor |
| Ao revisar a imagem e integrações | `./m wire`, `./m db`, `./m browser` | Observar rede, concorrência, reentrega e a tela |
| Ao mudar o esquema | `./m rehearse` | Testar compatibilidade e recusa da volta insegura |
| Em bancada reservada | `./m metrics`, `./m load` | Revisar sobreviventes e comparar distribuições |

Use `./m down` ao terminar o trabalho em `dev`. Para ramos que precisam da bancada em paralelo, atribua um projeto Compose e uma porta livres a cada um. Como no capítulo 1, registre os pares no `.env` de cada cópia, um valor por linha. Por exemplo, use `COMPOSE_PROJECT_NAME=exp-a` e `EXP_PORT=5101` na primeira e `COMPOSE_PROJECT_NAME=exp-b` e `EXP_PORT=5102` na segunda, antes de subir as bancadas. Uma falha na montagem do ambiente também bloqueia a entrega, mas merece um diagnóstico diferente de uma regra quebrada.

## Faça uma exploração de dez minutos

1. Na máquina, execute `./m up` e depois `./m run`. Abra `/balcao` na porta da bancada. Registre a remessa. Envie com Enter, repita, troque o peso e volte ao valor inicial. Anote qual etapa perde informação ou deixa o operador sem saída.
2. Pare a API com Ctrl+C e inicie-a de novo com `./m run`. Envie a mesma remessa **primeiro com outro peso válido**. Em memória, a chave foi esquecida e o novo pedido pode passar. Com o registro preservado em `./m rehearse`, a mudança de peso recebe conflito. Repetir o peso original e ver outra vez o número 1 não distinguiria as duas situações. Pare a API antes de continuar.
3. Se uma falha desaparecer ao repetir a suíte, preserve o primeiro log, versão, semente, ordem, carga da máquina e instante observado. Execute o caso isolado e depois junto dos vizinhos. Investigue primeiro estado compartilhado, relógio, prontidão e concorrência. Se precisar isolá-lo temporariamente, registre responsável, risco descoberto e prazo de retorno.

## Exercício final · Corte uma prova sem perder uma promessa

Abra o caderno. Escolha dois testes que parecem repetir a mesma história. Apague um deles em uma cópia, injete o defeito que ele deveria detectar e execute a seleção restante. Repita com o segundo defeito. Uma linha verde só interessa se você consegue dizer o que foi preservado.

**Resposta comentada.** Ao rodar `./m browser`, o cliente de `wire` já percorre a API nessa rede. Na mesma revisão e configuração podemos evitar abrir uma segunda rede só para repetir o cliente. Retirar `SnapshotTests` porque `HttpTests` já pede uma cotação é outra história. Renomeie `cents` no JSON como no capítulo 8 para ver a garantia perdida.

## Devolva a caixa a Bia

No início havia dois papéis e nenhum sinal de falha. Agora sabemos onde procurar. Uma chave alterada entre tentativas aparece no depósito. Uma resposta perdida depois da gravação aparece no intermediário. A confirmação esquecida fica pendente no broker. No navegador comparamos a tela com a resposta da API em memória. Em outra bancada comparamos a resposta com o PostgreSQL. Para provar que a etiqueta vista pelo operador é a mesma que ficou no banco, ainda precisaríamos seguir a mesma remessa da tela até a linha persistida. Um sistema de cobrança independente ainda precisaria fornecer sua própria evidência.

Escreva sua decisão final em quatro linhas. Qual risco você aceita? Qual teste o reduz? Que resultado observou? Que evidência faria você mudar de ideia?

Guarde junto de cada incidente a menor entrada conhecida, a consequência, o teste que acusa o problema e o que continua fora dele. É assim que a próxima caixa passa a ensinar algo à equipe.
