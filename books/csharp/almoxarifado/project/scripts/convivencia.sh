#!/usr/bin/env bash
set -euo pipefail
old=${1:-.anterior/Estoque.dll}
test -f "$old" || { echo "Recupere a versão 12 antes do ensaio." >&2; exit 1; }
tmp=$(mktemp -d)
pids=()
finish() {
    for p in "${pids[@]}"; do kill "$p" 2>/dev/null || :; wait "$p" || :; done
    rm -r -- "$tmp"
}
trap finish EXIT
dotnet build src/Estoque -warnaserror -o "$tmp/atual"
start() {
    touch "$tmp/$2.log"
    dotnet "$1" --urls http://127.0.0.1:0 > "$tmp/$2.log" 2>&1 &
    local pid=$!
    pids+=("$pid")
    for i in {1..250}; do
        url=$(sed -n 's/.*Now listening on: \(http:\/\/127\.0\.0\.1:[0-9]*\).*/\1/p' "$tmp/$2.log")
        if [[ -n $url ]]; then return; fi
        if ! kill -0 "$pid" 2>/dev/null; then
            echo "A API $2 encerrou antes de anunciar a porta." >&2
            sed -nE 's/^Unhandled exception[.] ([[:alnum:]_.]+Exception):.*/Tipo de erro: \1/p' "$tmp/$2.log" >&2
            exit 1
        fi
        sleep 0.1
    done
    echo "A API $2 não anunciou a porta no tempo esperado." >&2
    exit 1
}
start "$old" anterior
a=$url
start "$tmp/atual/Estoque.dll" atual
b=$url
test "$a" != "$b"

code=$(cat /proc/sys/kernel/random/uuid)
input=$(jq -nc --arg code "$code" '{code:$code,balance:2}')
id=$(curl -fsS "$a/pecas" --json "$input" | jq -er .id)
status=$(curl -sS -o /dev/null -w '%{http_code}' "$a/pecas/$id/local")
if [[ $status != 404 ]]; then
    echo "A versão 12 deveria devolver 404 em /local, recebi $status. Confira .anterior." >&2
    exit 1
fi
locality="$b/pecas/$id/local"
curl -fsS "$locality" | jq -e '.label=="PENDENTE"' >/dev/null
test "$(curl -sS -o /dev/null -w '%{http_code}' -X PUT "$locality" --json '{"label":"B-09"}')" = 204
op=$(cat /proc/sys/kernel/random/uuid)
order=$(jq -nc --arg k "$op" '{operation:$k,quantity:1}')
receipt() {
    local status
    status=$(curl -sS --max-time 15 -o "$tmp/$2" -w '%{http_code}' "$1/pecas/$id/pedidos" --json "$order")
    if [[ $status != 200 ]]; then
        echo "$2 recebeu $status em /pedidos, esperava 200." >&2
        exit 1
    fi
    jq -es --arg k "$op" --argjson i "$id" \
        'length==1 and .[0].operation==$k and .[0].partId==$i and .[0].quantity==1' \
        "$tmp/$2" >/dev/null || {
        echo "Comprovante ausente ou divergente em $2." >&2
        exit 1
    }
}
verify() {
    for api in "$a" "$b"; do
        curl -fsS "$api/pecas/$id" | jq -e '.balance==1' >/dev/null || {
            echo "Saldo incorreto após $1." >&2
            exit 1
        }
        curl -fsS "$api/pecas/$id/historico" | jq -e --arg k "$op" \
            'has("next") and .next==null and (.items|length)==1 and
             .items[0].operation==$k and .items[0].quantity==1' >/dev/null || {
            echo "Histórico incorreto após $1." >&2
            exit 1
        }
    done
}
receipt "$a" recibo
verify "a primeira saída"
receipt "$b" repetido
verify "a repetição"
cmp "$tmp/recibo" "$tmp/repetido"
curl -fsS "$locality" | jq -e '.label=="B-09"' >/dev/null
echo "OK — duas versões, peça $id, saldo 1 e local B-09"
