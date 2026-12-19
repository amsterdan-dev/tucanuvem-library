#!/usr/bin/env bash
set -euo pipefail
base=${1:?Informe a origem da API de teste}
dir=$(mktemp -d)
trap 'rm -r -- "$dir"' EXIT
curl -fsS --retry 25 --retry-all-errors --retry-delay 1 --max-time 5 \
    "$base/pronto" | jq -e '.banco=="estoque"' >/dev/null

call() {
    local expected=$1 path=$2 status
    shift 2
    status=$(curl -sS --max-time 10 -o "$dir/body" -D "$dir/header" \
        -w '%{http_code}' "$base$path" "$@")
    if [[ $status != "$expected" ]]; then
        echo "$path recebeu $status, esperava $expected" >&2
        exit 1
    fi
}
for mode in retiradas baixas; do
    code=$(cat /proc/sys/kernel/random/uuid)
    input=$(jq -nc --arg x "$code" '{code:$x,balance:3}')
    call 201 /pecas --json "$input"
    id=$(jq -er .id "$dir/body")
    grep -iq "^Location: /pecas/$id[[:space:]]*$" "$dir/header"
    call 409 /pecas --json "$input"
    route=/pecas/$id/$mode
    op=$(cat /proc/sys/kernel/random/uuid)
    order=$(jq -nc --arg x "$op" '{operation:$x,quantity:1}')
    call 400 "$route" --json "$(jq '.quantity=0' <<<"$order")"
    call 204 "$route" --json "$order"
    call 409 "$route" --json "$order"
    call 409 "$route" --json "$(jq '.quantity=4' <<<"$order")"
    call 200 "/pecas/$id"
    jq -e '.balance==2' "$dir/body" >/dev/null
    call 200 "/pecas?after=$((id-1))&limit=1"
    jq -e --argjson id "$id" 'length==1 and .[0].id==$id and
        .[0].balance==2 and .[0].issued==1' "$dir/body" >/dev/null
    echo "OK — $mode preservou saldo e histórico"
done
call 400 '/pecas?limit=101'

history="$base/pecas/$id/historico"
call 400 "/pecas/$id/historico?limit=0"
call 400 "/pecas/$id/historico?after=-1"
initial=$op
for i in 1 2; do
    op=$(cat /proc/sys/kernel/random/uuid)
    call 204 "$route" --json "$(jq -nc --arg x "$op" '{operation:$x,quantity:1}')"
    if [[ $i == 1 ]]; then
        middle=$op
        curl -fsS "$history?limit=2" | jq -e --arg a "$initial" --arg b "$middle" \
            'has("next") and .next==null and [.items[].operation]==[$a,$b]' >/dev/null
    fi
done
first=$(curl -fsS "$history?limit=2")
jq -e --arg a "$initial" --arg b "$middle" \
    '[.items[].operation]==[$a,$b] and [.items[].quantity]==[1,1]' <<<"$first" >/dev/null
next=$(jq -er '.next' <<<"$first")
jq -e '(.items|length)==2 and .items[0].id<.items[1].id and .next==.items[1].id' \
    <<<"$first" >/dev/null
curl -fsS "$history?after=$next&limit=2" | jq -e --arg op "$op" --argjson n "$next" \
    '(.items|length)==1 and .items[0].id>$n and .items[0].operation==$op and .next==null' >/dev/null
curl -fsS "$history?after=$next&limit=1" | jq -e --arg op "$op" \
    'has("next") and .next==null and [.items[].operation]==[$op]' >/dev/null
echo 'OK — três movimentos em duas páginas'

new=$(cat /proc/sys/kernel/random/uuid)
call 201 /pecas --json "$(jq -nc --arg c "$new" '{code:$c,balance:2}')"
target=$(jq -er .id "$dir/body")
key=$(cat /proc/sys/kernel/random/uuid)
request=$(jq -nc --arg op "$key" '{operation:$op,quantity:1}')
path="/pecas/$target/pedidos"
send() {
    curl --max-time 15 -sS -o "$dir/$1" -w '%{http_code}' "$base$path" \
        --json "$request" > "$dir/$1.code"
    test "$(cat "$dir/$1.code")" = 200
}
send a & left=$!
send b & right=$!
wait "$left"
wait "$right"
cmp "$dir/a" "$dir/b"
call 200 "$path" --json "$request"
cmp "$dir/a" "$dir/body"
jq -e --arg k "$key" --argjson t "$target" \
    '.operation==$k and .partId==$t and .quantity==1' "$dir/body" >/dev/null
call 409 "$path" --json "$(jq '.quantity=2' <<<"$request")"
call 409 "/pecas/$id/pedidos" --json "$request"
call 200 "/pecas/$target"
jq -e '.balance==1' "$dir/body" >/dev/null
call 200 "/pecas/$target/historico"
jq -e --arg k "$key" '(.items|length)==1 and .items[0].operation==$k' "$dir/body" >/dev/null
echo 'OK — três confirmações, uma saída'

location="/pecas/$target/local"
call 200 "$location"
jq -e '.label=="PENDENTE"' "$dir/body" >/dev/null
call 400 "$location" -X PUT --json '{"label":" "}'
call 204 "$location" -X PUT --json '{"label":" a-07 "}'
call 200 "$location"
jq -e '.label=="A-07"' "$dir/body" >/dev/null
echo 'OK — localização de cadastro novo e atribuição'
