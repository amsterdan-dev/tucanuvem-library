#!/usr/bin/env bash
set -euo pipefail
dc() { docker compose -p "$project" -f compose.lab.yaml "$@"; }
project=${1:?Projeto descartável}
client() { dc run --rm -T client "$@"; }
ready() {
    client curl -fsS --retry 15 --retry-all-errors --retry-delay 1 \
        --max-time 2 http://gateway:8080/pronto
}
post() {
    local grams=$1
    local data="{\"shipment\":\"11111111-1111-4111-8111-111111111$grams\",\"grams\":$grams}"
    client curl --max-time 16 -sS -o /dev/null -w '%{http_code}' \
        --json "$data" http://gateway:8080/despachos
}
ready
client curl -fsS --retry 15 --retry-all-errors --retry-delay 1 http://partner:8090
test "$(post 801)" = 200
test "$(post 802)" = 502
test "$(post 803)" = 504

post 804 &
pending=$!
client bash -ec '
for i in {1..100}; do
    if curl -fsS http://partner:8090 | jq -e ".[\"804\"] == 1"; then exit 0; fi
    sleep 0.05
done
exit 1'
dc kill -s KILL gateway
if wait "$pending"; then echo 'Cliente recebeu resposta antes da queda'; exit 1; fi
dc start gateway
ready
test "$(post 804)" = 200
client curl -fsS http://partner:8090 |
    client jq -e '. == {"801":2,"802":1,"803":2,"804":2}'
echo 'OK — perda, JSON inválido, prazo e queda'
