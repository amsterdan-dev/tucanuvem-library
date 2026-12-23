#!/usr/bin/env bash
set -euo pipefail
base=${1:?Informe o endereço da API}
tmp=$(mktemp -d)
trap 'rm -r -- "$tmp"' EXIT

# Só repetimos a sondagem de leitura enquanto o servidor inicia.
ready=
for i in {1..50}; do
    if curl -fs --max-time 2 "$base/pronto" | jq -e '.service=="expedicao"' >/dev/null; then
        ready=yes
        break
    fi
    sleep 0.2
done
test "$ready" = yes || { echo 'API indisponível' >&2; exit 1; }

post() {
    local name=$1 status=$2 path=$3 actual
    shift 3
    actual=$(curl -sS --max-time 5 -o "$tmp/$name" -D "$tmp/$name.h" \
        -w '%{http_code}' -X POST "$base/$path" "$@")
    if [[ $actual != "$status" ]]; then
        echo "$name recebeu $actual, esperava $status" >&2
        exit 1
    fi
}

id=$(cat /proc/sys/kernel/random/uuid)
data=$(jq -nc --arg id "$id" '{shipment:$id,grams:501}')
post first 200 etiquetas --json "$data"
post again 200 etiquetas --json "$data"
for file in first again; do
    jq -e --arg id "$id" --arg file "$file" '
        if .shipment != $id then error("\($file) devolveu outra remessa")
        elif .grams != 501 then error("\($file) deveria devolver 501 g")
        elif (.number|type) != "number" then error("\($file) exige number numérico")
        elif .number <= 0 or .number != (.number|floor) then
            error("\($file) exige number inteiro positivo")
        else true end' "$tmp/$file" >/dev/null
done
if [[ $(jq .number "$tmp/first") != $(jq .number "$tmp/again") ]]; then
    echo 'A repetição mudou o número da etiqueta.' >&2
    exit 1
fi
post conflict 409 etiquetas --json "$(jq '.grams=502' <<<"$data")"
grep -iq '^Content-Type: application/problem+json' "$tmp/conflict.h"
jq -e '.status==409' "$tmp/conflict" >/dev/null
post recovered 200 etiquetas --json "$data"
jq -e --slurpfile original "$tmp/first" '. == $original[0]' "$tmp/recovered" >/dev/null
post broken 400 etiquetas --json '{'
echo 'OK — repetição, conflito e JSON inválido'

post quote 201 cotacoes/501
key=$(jq -er '.id' "$tmp/quote")
grep -iq "^Location: /cotacoes/$key[[:space:]]*$" "$tmp/quote.h"
curl -fsS --max-time 5 "$base/cotacoes/$key" |
    jq -e --arg id "$key" '.id==$id and .grams==501 and .cents==1440' >/dev/null
echo 'OK — criação e leitura da cotação'
