#!/usr/bin/env bash
set -euo pipefail
export LAB_PASSWORD=$(docker run --rm --entrypoint cat postgres:18.7-alpine /proc/sys/kernel/random/uuid)
test -n "$LAB_PASSWORD"
trial_id=$(docker run --rm --entrypoint cat mcr.microsoft.com/dotnet/sdk:10.0.405 /proc/sys/kernel/random/uuid)
project="exp-release-${trial_id:?}"
echo "Ensaio $project" >&2
dc() { docker compose -p "$project" -f compose.lab.yaml "$@"; }
sql() { dc exec -T db psql -X -qAt -v ON_ERROR_STOP=1 -U postgres "$@"; }
trap 'dc down --volumes --rmi local' EXIT
dc up -d --wait db
sql < sql/001-up.sql
dc up -d --build api
dc run --rm --build -T client bash /proof/rede.sh http://api:8080
before=$(sql -c 'SELECT request, shipment, grams, number FROM labels')
test -n "$before"
id=$(sql -c 'SELECT shipment FROM labels')
number=$(sql -c 'SELECT number FROM labels')
smoke() {
    dc up -d --force-recreate api
    dc run --rm -T client bash -ec '
        curl -fsS --max-time 2 --retry 15 --retry-all-errors --retry-delay 1 \
            http://api:8080/pronto | jq -e ".service==\"expedicao\""
        url=http://api:8080/etiquetas
        data=$(jq -nc --arg id "$1" "{shipment:\$id,grams:501}")
        conflict=$(jq -c ".grams=502" <<<"$data")
        status=$(curl -sS --max-time 5 -o /tmp/conflict -w "%{http_code}" --json "$conflict" "$url")
        if [[ $status != 409 ]]; then
            echo "A API reiniciada recebeu outro peso e devolveu $status. Esperava 409." >&2
            exit 1
        fi
        status=$(curl -sS --max-time 5 -o /tmp/label -w "%{http_code}" --json "$data" "$url")
        test "$status" = 200
        jq -e --arg id "$1" --argjson n "$2" \
            ".shipment==\$id and .grams==501 and .number==\$n" /tmp/label
    ' -- "$id" "$number"
    test "$(sql -c 'SELECT request, shipment, grams, number FROM labels')" = "$before"
}
sql < sql/002-up.sql
smoke
sql -c 'UPDATE labels SET printed_at=now()'
if report=$(sql < sql/002-down.sql 2>&1); then
    echo 'Reversão indevida' >&2
    exit 1
fi
[[ $report == *'Reversão perderia impressões'* ]]
test "$(sql -c 'SELECT count(printed_at) FROM labels')" = 1
echo 'OK — reversão destrutiva recusada'
# Anule somente a marca sintética desta prova descartável.
sql -c 'UPDATE labels SET printed_at=NULL'
sql < sql/002-down.sql
test "$(sql -c "SELECT count(*) FROM information_schema.columns
    WHERE table_schema='public' AND table_name='labels' AND column_name='printed_at'")" = 0
smoke
sql < sql/002-up.sql
smoke
echo 'OK — ida, volta e reaplicação preservaram a etiqueta'
