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
    client bash -ec '
        status=$(curl --max-time 110 -sS -o /tmp/body -w "%{http_code}" \
            --json "$1" http://gateway:8080/despachos)
        if [[ $status != 200 ]]; then echo "$status"; exit 0; fi
        if [[ $(jq -r .grams <<<"$1") == 805 ]]; then
            echo "Envio de 805 g esperava 502 e recebeu 200 com $(jq -r .grams /tmp/body) g." >&2
            exit 1
        fi
        jq -er --argjson sent "$1" "
            select(.shipment==\$sent.shipment and .grams==\$sent.grams
                and (.number|type)==\"number\" and .number>0)
            | [.shipment,.shipment,.grams,.number] | join(\"|\")
        " /tmp/body
    ' -- "$data"
}
ready
client curl -fsS --retry 15 --retry-all-errors --retry-delay 1 --max-time 2 http://partner:8090
first=$(post 801)
test "$(post 802)" = 502
if [[ $(post 803) != 504 ]]; then
    echo 'O prazo de 803 g deveria terminar antes da resposta. Confira LAB_WINDOW.' >&2
    exit 1
fi
test "$(post 805)" = 502

export LAB_WINDOW=90
dc up -d --no-deps --force-recreate gateway
ready
post 804 &
pending=$!
dc exec -T partner bash -ec '
for i in {1..400}; do
    if curl -fsS --max-time 2 http://localhost:8090 | jq -e ".[\"804\"] == 1"; then exit 0; fi
    sleep 0.05
done
exit 1'
dc kill -s KILL gateway
if wait "$pending"; then
    echo 'Cliente recebeu resposta antes da queda'; exit 1
else
    rc=$?
    [[ $rc == 52 || $rc == 56 ]] || { echo "Falha inesperada no cliente: $rc"; exit 1; }
fi
dc start gateway
ready
again=$(post 804)
client curl -fsS --max-time 2 http://partner:8090 |
    client jq -e '. == {"801":2,"802":1,"803":2,"804":2,"805":1}'
rows=$(dc exec -T db psql -X -qAt -v ON_ERROR_STOP=1 -U postgres -c '
    SELECT request,shipment,grams,number FROM labels
    WHERE grams BETWEEN 801 AND 805 ORDER BY grams')
for weight in 801 802 803 804 805; do
    id="11111111-1111-4111-8111-111111111$weight"
    readout=
    while IFS= read -r row; do
        if [[ $row == "$id|$id|$weight|"* ]]; then readout=$row; fi
    done <<<"$rows"
    [[ -n $readout ]] || { echo "Confira a gravação de $weight g." >&2; exit 1; }
    if [[ $weight == 801 ]]; then test "$readout" = "$first"; fi
    if [[ $weight == 804 ]]; then test "$readout" = "$again"; fi
done
echo 'OK — perda, JSON inválido, prazo e queda'
