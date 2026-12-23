# 13. A mensagem que voltou para a fila

Agora a ordem de expedição vem do armazém. O primeiro trabalhador recebe a mensagem, cria a etiqueta e para antes de confirmar a leitura. O segundo abre a fila. Pode imprimir?

Pegue dois papéis. Em um anote o **ID da mensagem**. No outro anote o **ID da remessa**. O primeiro permite conversar com o broker sobre aquela entrega. O segundo identifica o efeito que o negócio quer realizar uma vez. Se o armazém publicar duas mensagens para a mesma caixa, os papéis deixam de coincidir até como contagem.

## Observe o intervalo entre fazer e avisar

Usaremos Redis Streams em uma rede descartável. Sem portas do broker no computador. A prova nasce com o broker vazio e duas identidades de consumidor dentro do mesmo grupo.

**Em `compose.lab.yaml`, substitua**

```yaml
    command: ["python3", "/proof/partner.py"]
  client:
```

**Por**

```yaml
    command: ["python3", "/proof/partner.py"]
  broker:
    image: redis:8.6.10-alpine
    healthcheck:
      test: ["CMD", "redis-cli", "ping"]
      interval: 1s
      timeout: 2s
      retries: 30
  client:
```

Leia esta sequência antes de criar o consumidor. São comandos do `redis-cli` dentro de `broker`. Em `XADD` o asterisco pede um ID novo. Em `XREADGROUP` o sinal de maior pede uma entrada ainda não entregue ao grupo. As aspas no shell que veremos adiante impedem que o terminal interprete esses símbolos.

```text
XGROUP CREATE orders desks 0 MKSTREAM
XADD orders * parcel {"shipment":"11111111-1111-4111-8111-111111111905","grams":905}
XREADGROUP GROUP desks first COUNT 1 STREAMS orders >
XPENDING orders desks
XAUTOCLAIM orders desks second 0 0-0 COUNT 1
```

Depois de [ler com o grupo](https://redis.io/docs/latest/commands/xreadgroup/), a mensagem fica pendente. [XAUTOCLAIM](https://redis.io/docs/latest/commands/xautoclaim/) transfere a posse de entradas ociosas a outro consumidor. O primeiro zero é o tempo mínimo de inatividade em milissegundos. Aqui sabemos que o primeiro já parou. Em operação, um limite tão baixo pode tomar o trabalho de alguém que ainda está processando. O segundo argumento `0-0` começa a busca pelo início.

## Atravesse a janela de duplicação de propósito

**Arquivo `scripts/messages.sh`**

```bash
#!/usr/bin/env bash
set -euo pipefail
project=${1:?Projeto descartável}
dc() { docker compose -p "$project" -f compose.lab.yaml "$@"; }
redis() { dc exec -T broker redis-cli --raw "$@"; }
deliver() {
    local id=$1 field=$2 body=$3
    test "$id" = "$message" && test "$field" = parcel || return 1
    dc run --rm -T client bash -ec '
        response=$(curl -fsS --max-time 5 --json "$1" http://api:8080/etiquetas)
        jq -er --argjson parcel "$1" "
            select(.shipment==\$parcel.shipment and .grams==\$parcel.grams
                and (.number|type)==\"number\" and .number>0 and .number==(.number|floor))
            | .number" <<<"$response"
    ' -- "$body"
}

test "$(redis XGROUP CREATE orders desks 0 MKSTREAM)" = OK
data='{"shipment":"11111111-1111-4111-8111-111111111905","grams":905}'
message=$(redis XADD orders '*' parcel "$data")
[[ $message =~ ^[0-9]+-[0-9]+$ ]]

readout=$(redis XREADGROUP GROUP desks first COUNT 1 STREAMS orders '>')
mapfile -t rows <<<"$readout"
test "${rows[0]}" = orders
number=$(deliver "${rows[1]}" "${rows[2]}" "${rows[3]}")
echo "Processado $message como $number, sem ACK"
pending=$(redis XPENDING orders desks)
test "${pending%%$'\n'*}" = 1

claim=$(redis XAUTOCLAIM orders desks second 0 0-0 COUNT 1)
mapfile -t rows <<<"$claim"
again=$(deliver "${rows[1]}" "${rows[2]}" "${rows[3]}")
test "$again" = "$number"
saved=$(dc exec -T db psql -X -qAt -v ON_ERROR_STOP=1 -U postgres -c '
    SELECT request,shipment,grams,number FROM labels WHERE grams=905')
shipment=11111111-1111-4111-8111-111111111905
test "$saved" = "$shipment|$shipment|905|$number"
test "$(redis XACK orders desks "$message")" = 1
pending=$(redis XPENDING orders desks)
test "${pending%%$'\n'*}" = 0
echo "Reentrega $message como $again, sem pendências"
```

`mapfile` lê as linhas emitidas por `redis-cli --raw` em um vetor no Bash da máquina. Use Bash 4 ou superior. O consumidor é um exercício em Bash que coordena dois clientes executados em containers. O contrato HTTP permanece o mesmo. O formato simplificado pressupõe um único evento de um campo e JSON em uma linha. A primeira posição representa o stream na leitura e o próximo cursor na retomada. As três seguintes carregam o ID, o nome do campo e o valor. Um consumidor permanente usaria uma biblioteca do protocolo, percorreria cursores e trataria mensagens que falham repetidamente.

A primeira entrega termina sem [XACK](https://redis.io/docs/latest/commands/xack/). A segunda precisa devolver o mesmo número e só então confirmar o ID. Essa confirmação remove a pendência do grupo. A entrada pode continuar no histórico do stream.

A segunda entrega pode concordar com a primeira e ambas trazerem um número incorreto. Antes de confirmar o processamento ao Redis, o teste procura no PostgreSQL a combinação exata de chave, remessa, peso e número. A leitura direta é uma ferramenta da bancada. Em um serviço real, cada consumidor precisa de uma forma de confirmar o resultado compatível com a fronteira do serviço que emite etiquetas.

**Em `scripts/db.sh`, substitua**

```bash
echo 'OK — cinco remessas, cinco registros'
```

**Por**

```bash
echo 'OK — cinco remessas, cinco registros'
dc up -d --wait broker
bash scripts/messages.sh "$project"
test "$(sql -c 'SELECT count(*) FROM labels WHERE grams=905')" = 1
echo 'OK — uma emissão para duas entregas'
```

```bash
# Máquina
bash scripts/db.sh
./m db
```

Compare as linhas `Processado` e `Reentrega`. O mesmo número apareceu duas vezes. O segundo `XPENDING` encontrou zero. O PostgreSQL respondeu uma linha de 905 g. São observações diferentes. O grupo também teria zero pendências se alguém confirmasse antes de chamar a API e perdesse a caixa.

## Exercício · Um produtor apressado

Imagine dois `XADD` com o mesmo corpo. Que identificador deve chegar ao banco?

**Resposta comentada.** Preserve `shipment` nas duas requisições e confirme cada ID do broker depois do efeito correspondente. Se a chave de negócio fosse o ID de publicação, uma segunda publicação ganharia outra etiqueta. A experiência demonstra processamento idempotente na entrega repetida, dentro do contrato de armazenamento que construímos. A sobrevivência do próprio Redis a uma falha de disco é uma investigação separada.

## Quem contou duas vezes?

O consumidor processou duas entregas e o depósito tem uma etiqueta. O relatório deveria exibir um ou dois?

**Resposta comentada.** Use nomes diferentes para as medidas. Foram duas entregas ao consumidor e uma emissão confirmada. Para ligar as duas observações, conserve a identidade da remessa. Um total agregado pode esconder uma remessa duplicada junto de outra que nunca foi processada.

**A seguir** · [Uma dependência que compila](14%20-%20Uma%20depend%C3%AAncia%20que%20compila.md)
