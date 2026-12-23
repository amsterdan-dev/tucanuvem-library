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

check_offer() {
    local grams=$1 zone=$2 carrier=$3 cents=$4
    post /cotacoes 201 "$(jq -nc --argjson g "$grams" --arg z "$zone" '{grams:$g,zone:$z}')"
    jq -e --arg c "$carrier" --argjson price "$cents" \
        '.carrier==$c and .cents==$price and .status=="Pending"' /tmp/reply
    local id
    id=$(jq -er .id /tmp/reply)
    curl -fsS --max-time 8 "$base/cotacoes/$id" |
        jq -e --slurpfile sent /tmp/reply '.==$sent[0]'
}
check_offer 1001 serra norte 1681
check_offer 10000 cidade norte 9420
check_offer 10001 cidade sul 5850
check_offer 19844 serra serra 3900
post /cotacoes 422 '{"grams":19845,"zone":"serra"}'
post /cotacoes 400 '{"grams":0,"zone":"cidade"}'
post /cotacoes 422 '{"grams":30000,"zone":"serra"}'
post /cotacoes 201 '{"grams":10001,"zone":"serra"}'
jq -e '.carrier == "serra" and .cents == 2859 and .status == "Pending"' /tmp/reply
path="/cotacoes/$(jq -er .id /tmp/reply)"
post "$path/acietar" 404
curl -fsS --max-time 8 "$base$path" |
    jq -e --arg id "${path##*/}" '.id==$id and .status=="Pending"'
post "$path/aceitar" 200
jq -e '.status=="Accepted"' /tmp/reply
post "$path/aceitar" 200
jq -e '.status=="Accepted"' /tmp/reply
post "$path/recusar" 409
check() {
    curl -fsS --max-time 8 "$base$1" | jq -e --arg id "${1##*/}" --arg status "$2" \
        '.id==$id and .status==$status and .carrier=="serra" and .cents==2859'
}
check "$path" Accepted
post /cotacoes 201 '{"grams":10001,"zone":"serra"}'
second="/cotacoes/$(jq -er .id /tmp/reply)"
test "$second" != "$path"
post "$second/recusar" 200
jq -e '.status=="Declined"' /tmp/reply
post "$second/recusar" 200
jq -e '.status=="Declined"' /tmp/reply
post "$second/aceitar" 409
check "$second" Declined
check "$path" Accepted
echo "Cotação confirmada na imagem Release."
