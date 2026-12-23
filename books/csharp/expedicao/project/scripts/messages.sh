#!/usr/bin/env bash
set -euo pipefail
project=${1:?Projeto descartável}
dc() { docker compose -p "$project" -f compose.lab.yaml "$@"; }
redis() { dc exec -T broker redis-cli --raw "$@"; }
deliver() {
    local id=$1 field=$2 body=$3
    test "$id" = "$message" && test "$field" = parcel || return 1
    dc run --rm -T client bash -ec '
        response=$(curl -fsS --max-time 5 --json "$1" http://api:8080/etiquetas)
        jq -er --argjson parcel "$1" "
            select(.shipment==\$parcel.shipment and .grams==\$parcel.grams
                and (.number|type)==\"number\" and .number>0 and .number==(.number|floor))
            | .number" <<<"$response"
    ' -- "$body"
}

test "$(redis XGROUP CREATE orders desks 0 MKSTREAM)" = OK
data='{"shipment":"11111111-1111-4111-8111-111111111905","grams":905}'
message=$(redis XADD orders '*' parcel "$data")
[[ $message =~ ^[0-9]+-[0-9]+$ ]]

readout=$(redis XREADGROUP GROUP desks first COUNT 1 STREAMS orders '>')
mapfile -t rows <<<"$readout"
test "${rows[0]}" = orders
number=$(deliver "${rows[1]}" "${rows[2]}" "${rows[3]}")
echo "Processado $message como $number, sem ACK"
pending=$(redis XPENDING orders desks)
test "${pending%%$'\n'*}" = 1

claim=$(redis XAUTOCLAIM orders desks second 0 0-0 COUNT 1)
mapfile -t rows <<<"$claim"
again=$(deliver "${rows[1]}" "${rows[2]}" "${rows[3]}")
test "$again" = "$number"
saved=$(dc exec -T db psql -X -qAt -v ON_ERROR_STOP=1 -U postgres -c '
    SELECT request,shipment,grams,number FROM labels WHERE grams=905')
shipment=11111111-1111-4111-8111-111111111905
test "$saved" = "$shipment|$shipment|905|$number"
test "$(redis XACK orders desks "$message")" = 1
pending=$(redis XPENDING orders desks)
test "${pending%%$'\n'*}" = 0
echo "Reentrega $message como $again, sem pendências"
