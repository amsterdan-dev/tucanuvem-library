#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."
export COMPOSE_PROJECT_NAME="vitrine-rede-$$"
BANCO_CHAVE=$(docker run --rm --network none mcr.microsoft.com/dotnet/sdk:10.0.405 cat /proc/sys/kernel/random/uuid)
export BANCO_CHAVE
export BANCO_ALVO=vitrine
lab() { docker compose -f compose.rede.yaml "$@"; }
trap 'lab down --volumes --rmi local' EXIT
sonda() { lab exec -T sonda "$@"; }
preco() {
    sonda curl -fsS --max-time 5 http://api:8080/busca/2 |
        sonda jq -e 'length==5 and .[0].centavos==2001 and .[4].centavos==2005'
}
implantar() {
    export LOTE="$1" NOVA="$2"
    lab up -d --no-deps --force-recreate api
    sonda curl -fsS --retry 30 --retry-delay 1 --retry-connrefused \
        --max-time 4 http://api:8080/pronto | grep -F Healthy
    sonda curl -fsS http://api:8080/busca/1 >/dev/null
    preco
}
medir() {
    local rc=0 saida
    saida=$(lab run --rm --no-deps -T carga) || rc=$?
    echo "$saida"
    test "$rc" = "$1"
    printf '%s\n' "$saida" | sed -n 's/^VITRINE //p' |
        sonda jq -es --argjson rc "$rc" '
          length==1 and (.[0] | .n==50 and .corretas==1 and .perdidas==0 and
          (if $rc==99 then .p95>=250 and .boas<0.99 else .p95<250 and .boas>=0.99 end))'
}
lab build api sonda
lab up -d --wait db sonda
sql() { lab exec -T db psql -X -v ON_ERROR_STOP=1 -U aluno -d vitrine "$@"; }
formato() {
    sonda curl -fsS http://api:8080/busca/1 | sonda jq -e "$1"
}
implantar true false
sql <db/expandir.sql
sql -c 'UPDATE produto SET revisao=CASE codigo WHEN 2 THEN 4 ELSE 7 END WHERE loja=1 AND codigo IN (2,4)'
formato '. == [range(1;6) as $i | {codigo:$i,centavos:(1000+$i)}]'
implantar false true
formato '. == [range(1;6) as $i | {codigo:$i,centavos:(1000+$i),revisao:([1,4,1,7,1][$i-1])}]'
medir 99
echo "Recuando com a coluna preservada"
implantar true false
formato '. == [range(1;6) as $i | {codigo:$i,centavos:(1000+$i)}]'
medir 0
implantar true true
formato '. == [range(1;6) as $i | {codigo:$i,centavos:(1000+$i),revisao:([1,4,1,7,1][$i-1])}]'
medir 0
resumo() {
    lab exec -T db psql -X -v ON_ERROR_STOP=1 -U aluno -d "$1" \
        -c 'COPY (SELECT * FROM produto ORDER BY loja,codigo) TO STDOUT' |
        lab exec -T db sha256sum
}
verificar() { lab exec -T api dotnet Api.dll conferir; }
verificar
antes=$(resumo vitrine)
lab exec -T db pg_dump -U aluno -d vitrine -Fc -f /tmp/seguro.dump
sql -c 'UPDATE produto SET centavos=99999 WHERE loja=2 AND codigo=3'
test "$(resumo vitrine)" != "$antes"
rc=0
verificar || rc=$?
test "$rc" = 3
lab exec -T db createdb -U aluno recuperada
lab exec -T db pg_restore -U aluno --exit-on-error --single-transaction \
    -d recuperada /tmp/seguro.dump
test "$(resumo recuperada)" = "$antes"
export BANCO_ALVO=recuperada
implantar true true
verificar
medir 0
echo "Dados restaurados e preços conferidos."
id=$(lab ps -q api)
lab stop api
test "$(docker inspect -f '{{.State.ExitCode}}' "$id")" = 0
echo "Ensaio concluído."
