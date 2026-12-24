#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."
chave() {
    docker run --rm --network none mcr.microsoft.com/dotnet/sdk:10.0.405 cat /proc/sys/kernel/random/uuid
}
rede=$(chave)
export COMPOSE_PROJECT_NAME="ingressos-rede-${rede:?}"
echo "Ensaio $COMPOSE_PROJECT_NAME"
BANCO_CHAVE=$(chave)
ADMIN_CHAVE=$(chave)
export BANCO_CHAVE ADMIN_CHAVE
lab() { docker compose -f compose.rede.yaml "$@"; }
sonda() { lab exec -T sonda "$@"; }
banco() { lab exec -T db "$@"; }
sql() { banco psql -v ON_ERROR_STOP=1 -U aluno -d "$@"; }
assinatura() {
    sql "$1" -c 'COPY (SELECT * FROM eventos ORDER BY sessao, versao) TO STDOUT' |
        banco sha256sum
}
trap 'lab down --volumes --rmi local' EXIT

lab up -d --build --wait db sonda
sql ingressos < db/leitura.sql
lab up -d --build a b
test "$(lab exec -T a id -u)" != 0
id=$(sonda cat /proc/sys/kernel/random/uuid)
esperar() {
    sonda curl -fsS --retry 40 --retry-delay 1 --retry-connrefused \
        "http://$1:8080/sessoes/$id" >/dev/null
}
esperar a
esperar b

sonda bash -seu -- "$id" <<'BASH'
set -o pipefail
a="http://a:8080/sessoes/$1"
b="http://b:8080/sessoes/$1"
cd "$(mktemp -d)"
reservar() {
    jq -nc --arg op "$(cat /proc/sys/kernel/random/uuid)" \
        '{operacao:$op, lugar:3, esperada:0}' > "$1.json"
    curl -sS -o "$1.out" -w '%{http_code}\n' --json "@$1.json" "$2/comandos" > "$1.status"
}
reservar um "$a" & p=$!
reservar dois "$b" & q=$!
wait "$p"
wait "$q"
test "$(sort *.status)" = $'200\n409'
ganhou=um
outro=$b
if grep -q 200 dois.status; then ganhou=dois; outro=$a; fi
curl -fsS --json "@$ganhou.json" "$outro/comandos" > repetido
cmp repetido "$ganhou.out"
op=$(jq -r .operacao repetido)
jq -e '.versao==1' repetido
test "$(curl -sS -o atraso -w '%{http_code}' "$b?minima=1")" = 409
jq -e '.atual==0 and .minima==1' atraso
curl -fsS -X POST "$b/projetar" | jq -e '.livres==[1,2,4]'
curl -fsS "$a?minima=1" | jq -e '.versao==1 and .livres==[1,2,4]'
jq -nc --arg op "$(cat /proc/sys/kernel/random/uuid)" --arg alvo "$op" \
    '{operacao:$op, lugar:3, esperada:1, cancelar:$alvo}' > cancelar
curl -fsS --json @cancelar "$a/comandos" | jq -e '.versao==2'
jq -nc --arg op "$(cat /proc/sys/kernel/random/uuid)" \
    '{operacao:$op, lugar:3, esperada:2}' > nova
curl -fsS --json @nova "$b/comandos" | jq -e '.versao==3'
curl -fsS -X POST "$a/projetar" | jq -e '.versao==3 and .livres==[1,2,4]'
curl -fsS "$b/versoes/2" | jq -e '.mapa.livres==[1,2,3,4]'
echo '200 + 409, recibo repetido, cancelamento e nova reserva'
BASH

test "$(sql ingressos -Atc 'SELECT count(*) FROM eventos')" = 3
antes=$(assinatura ingressos)
banco pg_dump -U aluno -Fc -t eventos ingressos |
    banco sh -ec 'cat > /tmp/eventos.dump'
banco createdb -U aluno restauro
banco pg_restore -U aluno -e -d restauro /tmp/eventos.dump
sql restauro < db/leitura.sql
depois=$(assinatura restauro)
test "$antes" = "$depois"
lab up -d --build c
esperar c
url="http://c:8080/sessoes/$id"
sonda curl -fsS "$url" | sonda jq -e '.versao==0'
sonda curl -fsS -X POST "$url/reconstruir" | sonda jq -e '.versao==3 and .livres==[1,2,4]'
sonda curl -fsS "$url/versoes/3" | sonda jq -e '.reservas==2 and .cancelamentos==1 and .pico==1'
depois=$(assinatura restauro)
test "$antes" = "$depois"
depois=$(assinatura ingressos)
test "$antes" = "$depois"
echo 'Três eventos idênticos nos dois bancos e mapa refeito'
