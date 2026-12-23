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
call 400 /pecas --json '{"code":"A\u0000B","balance":1}'
amounts() {
    local mode=$1 item path order operation quantity available=3
    call 201 /pecas --json "$(jq -nc --arg c "$(cat /proc/sys/kernel/random/uuid)" '{code:$c,balance:3}')"
    item=$(jq -er .id "$dir/body")
    call 200 "/pecas?after=$((item-1))&limit=1"
    jq -e --argjson i "$item" \
        'length==1 and .[0].id==$i and .[0].balance==3 and .[0].issued==0' "$dir/body" >/dev/null
    path=/pecas/$item/$mode
    local accepted=()
    for quantity in 2 2 1; do
        operation=$(cat /proc/sys/kernel/random/uuid)
        order=$(jq -nc --arg x "$operation" --argjson n "$quantity" '{operation:$x,quantity:$n}')
        if (( quantity > available )); then
            call 409 "$path" --json "$order"
        else
            call 204 "$path" --json "$order"
            accepted+=("$operation")
            available=$((available-quantity))
        fi
        call 200 "/pecas/$item"
        jq -e --argjson n "$available" '.balance==$n' "$dir/body" >/dev/null || {
            actual=$(jq -r '.balance' "$dir/body")
            echo "$mode perdeu a quantidade solicitada. Esperava saldo $available, recebi $actual." >&2
            exit 1
        }
        call 200 "/pecas?after=$((item-1))&limit=1"
        jq -e --argjson i "$item" --argjson n "$available" \
            'length==1 and .[0].id==$i and .[0].balance==$n and .[0].issued==(3-$n)' \
            "$dir/body" >/dev/null
    done
    call 200 "/pecas/$item/historico"
    jq -e --arg a "${accepted[0]}" --arg b "${accepted[1]}" \
        '[.items[].operation]==[$a,$b] and [.items[].quantity]==[2,1] and .next==null' \
        "$dir/body" >/dev/null
}
for mode in retiradas baixas; do
    amounts "$mode"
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
            'has("next") and .next==null and [.items[].operation]==[$a,$b]' >/dev/null || {
                echo 'Com dois movimentos e limite dois, esperava as duas operações e next nulo.' >&2
                exit 1
            }
    fi
done
first=$(curl -fsS "$history?limit=2")
jq -e --arg a "$initial" --arg b "$middle" \
    '[.items[].operation]==[$a,$b] and [.items[].quantity]==[1,1]' <<<"$first" >/dev/null
next=$(jq -er '.next' <<<"$first")
jq -e '(.items|length)==2 and .items[0].id<.items[1].id and .next==.items[1].id' \
    <<<"$first" >/dev/null
curl -fsS "$history?after=$next&limit=2" | jq -e --arg op "$op" --argjson n "$next" \
    '(.items|length)==1 and .items[0].id>$n and .items[0].operation==$op and .items[0].quantity==1 and has("next") and .next==null' >/dev/null
curl -fsS "$history?after=$next&limit=1" | jq -e --arg op "$op" \
    'has("next") and .next==null and [.items[].operation]==[$op]' >/dev/null
echo 'OK — três movimentos em duas páginas'

new=$(cat /proc/sys/kernel/random/uuid)
call 201 /pecas --json "$(jq -nc --arg c "$new" '{code:$c,balance:3}')"
target=$(jq -er .id "$dir/body")
key=$(cat /proc/sys/kernel/random/uuid)
request=$(jq -nc --arg op "$key" '{operation:$op,quantity:1}')
path="/pecas/$target/pedidos"
call 400 "$path" --json "$(jq '.operation="00000000-0000-0000-0000-000000000000"' <<<"$request")"
call 400 "$path" --json "$(jq '.quantity=0' <<<"$request")"
call 200 "/pecas/$target"
jq -e '.balance==3' "$dir/body" >/dev/null
call 200 "/pecas/$target/historico"
jq -e 'has("next") and .items==[] and .next==null' "$dir/body" >/dev/null
send() {
    curl --max-time 15 -sS -o "$dir/$1" -w '%{http_code}' "$base$path" \
        --json "$request" > "$dir/$1.code"
    local status
    status=$(cat "$dir/$1.code")
    if [[ $status != 200 ]]; then
        echo "Envio $1 em $path recebeu $status, esperava 200." >&2
        return 1
    fi
}
send a & left=$!
send b & right=$!
left_status=0
right_status=0
wait "$left" || left_status=$?
wait "$right" || right_status=$?
if (( left_status )); then exit "$left_status"; fi
if (( right_status )); then exit "$right_status"; fi
cmp "$dir/a" "$dir/b"
call 200 "$path" --json "$request"
cmp "$dir/a" "$dir/body"
jq -e --arg k "$key" --argjson t "$target" \
    '.operation==$k and .partId==$t and .quantity==1' "$dir/body" >/dev/null
call 409 "$path" --json "$(jq '.quantity=2' <<<"$request")"
call 200 "/pecas/$target"
jq -e '.balance==2' "$dir/body" >/dev/null
call 200 "/pecas/$target/historico"
jq -e --arg k "$key" '(.items|length)==1 and .items[0].operation==$k' "$dir/body" >/dev/null
# Uma peça distinta, duas operações, uma segunda via.
new=$(cat /proc/sys/kernel/random/uuid)
call 201 /pecas --json "$(jq -nc --arg c "$new" '{code:$c,balance:3}')"
item=$(jq -er .id "$dir/body")
path="/pecas/$item/pedidos"
call 409 "$path" --json "$request"
call 200 "/pecas/$item"
jq -e '.balance==3' "$dir/body" >/dev/null
call 200 "/pecas/$item/historico"
jq -e 'has("next") and .items==[] and .next==null' "$dir/body" >/dev/null
first_key=$(cat /proc/sys/kernel/random/uuid)
second_key=$(cat /proc/sys/kernel/random/uuid)
first_order=$(jq -nc --arg x "$first_key" '{operation:$x,quantity:2}')
second_order=$(jq -nc --arg x "$second_key" '{operation:$x,quantity:1}')
call 200 "$path" --json "$first_order"
jq -e --arg k "$first_key" --argjson i "$item" \
    '.operation==$k and .partId==$i and .quantity==2' "$dir/body" >/dev/null
cp "$dir/body" "$dir/first"
call 200 "/pecas/$item"
jq -e '.balance==1' "$dir/body" >/dev/null
call 200 "$path" --json "$second_order"
jq -e --arg k "$second_key" --argjson i "$item" \
    '.operation==$k and .partId==$i and .quantity==1' "$dir/body" >/dev/null
call 200 "/pecas/$item"
jq -e '.balance==0' "$dir/body" >/dev/null
call 200 "$path" --json "$first_order"
cmp "$dir/first" "$dir/body"
third_key=$(cat /proc/sys/kernel/random/uuid)
call 409 "$path" --json "$(jq -nc --arg x "$third_key" '{operation:$x,quantity:1}')"
call 200 "/pecas/$item"
jq -e '.balance==0' "$dir/body" >/dev/null
call 200 "/pecas/$item/historico"
jq -e --arg a "$first_key" --arg b "$second_key" \
    '[.items[].operation]==[$a,$b] and [.items[].quantity]==[2,1] and .next==null' \
    "$dir/body" >/dev/null
echo 'OK — recibo original recuperado com saldo zero'
echo 'OK — três confirmações, uma saída'

location="/pecas/$target/local"
call 200 "$location"
jq -e '.label=="PENDENTE"' "$dir/body" >/dev/null
call 400 "$location" -X PUT --json '{"label":" "}'
call 204 "$location" -X PUT --json '{"label":" a-07 "}'
call 200 "$location"
jq -e '.label=="A-07"' "$dir/body" >/dev/null
for label in ' ' ' pendente ' '1234567890123456789012345' 'A\u0000B'; do
    call 400 "$location" -X PUT --json "{\"label\":\"$label\"}"
    call 200 "$location"
    jq -e '.label=="A-07"' "$dir/body" >/dev/null
done
call 204 "$location" -X PUT --json '{"label":"123456789012345678901234"}'
call 200 "$location"
jq -e '.label=="123456789012345678901234"' "$dir/body" >/dev/null
call 204 "$location" -X PUT --json '{"label":"A-07"}'
call 200 "$location"
jq -e '.label=="A-07"' "$dir/body" >/dev/null
echo "OK — localização de cadastro novo e atribuição, peça $target"
