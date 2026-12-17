#!/usr/bin/env bash
set -euo pipefail
base=http://api:8080
curl -fsS --retry 15 --retry-delay 1 --retry-connrefused --max-time 5 "$base/pronto" |
    jq -e '.service == "cotador"'

post() {
    local path=$1 expected=$2 body=${3:-} code
    code=$(curl -sS --max-time 8 -H 'Content-Type: application/json' \
        -o /tmp/reply -w '%{http_code}' -d "$body" "$base$path")
    if [[ $code != "$expected" ]]; then
        echo "$path respondeu $code. Esperávamos $expected." >&2
        exit 1
    fi
    echo "$path $code"
}

post /cotacoes 400 '{"grams":0,"zone":"cidade"}'
post /cotacoes 422 '{"grams":30000,"zone":"serra"}'
post /cotacoes 201 '{"grams":10001,"zone":"serra"}'
jq -e '.carrier == "serra" and .cents == 2859 and .status == "Pending"' /tmp/reply
path="/cotacoes/$(jq -er .id /tmp/reply)"
post "$path/aceitar" 200
post "$path/aceitar" 200
post "$path/recusar" 409
curl -fsS --max-time 8 "$base$path" | jq -e '.status == "Accepted" and .cents == 2859'
echo "Cotação confirmada na imagem Release."
