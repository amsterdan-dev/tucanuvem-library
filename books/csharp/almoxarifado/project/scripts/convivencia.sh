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
    pids+=("$!")
    for i in {1..250}; do
        url=$(sed -n 's/.*Now listening on: \(http:\/\/127\.0\.0\.1:[0-9]*\).*/\1/p' "$tmp/$2.log")
        if [[ -n $url ]]; then return; fi
        sleep 0.1
    done
    echo "Sem porta para $2" >&2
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
test "$(curl -sS -o /dev/null -w '%{http_code}' "$a/pecas/$id/local")" = 404
locality="$b/pecas/$id/local"
curl -fsS "$locality" | jq -e '.label=="PENDENTE"' >/dev/null
curl -fsS -X PUT "$locality" --json '{"label":"B-09"}'
op=$(cat /proc/sys/kernel/random/uuid)
order=$(jq -nc --arg k "$op" '{operation:$k,quantity:1}')
curl -fsS "$a/pecas/$id/pedidos" --json "$order" > "$tmp/recibo"
curl -fsS "$b/pecas/$id/pedidos" --json "$order" > "$tmp/repetido"
cmp "$tmp/recibo" "$tmp/repetido"
for api in "$a" "$b"; do
    curl -fsS "$api/pecas/$id" | jq -e '.balance==1' >/dev/null
done
curl -fsS "$locality" | jq -e '.label=="B-09"' >/dev/null
echo "OK — duas versões, peça $id, saldo 1 e local B-09"
