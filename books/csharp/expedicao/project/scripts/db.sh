#!/usr/bin/env bash
set -euo pipefail
export LAB_PASSWORD=$(docker run --rm --entrypoint cat postgres:18.7-alpine /proc/sys/kernel/random/uuid)
test -n "$LAB_PASSWORD"
trial_id=$(docker run --rm --entrypoint cat mcr.microsoft.com/dotnet/sdk:10.0.405 /proc/sys/kernel/random/uuid)
project="exp-db-${trial_id:?}"
echo "Ensaio $project" >&2
dc() { docker compose -p "$project" -f compose.lab.yaml "$@"; }
sql() { dc exec -T db psql -X -qAt -v ON_ERROR_STOP=1 -U postgres "$@"; }
trap 'dc down --volumes --rmi local' EXIT
dc up -d --wait db
sql < sql/001-up.sql

sql <<'SQL'
BEGIN;
INSERT INTO labels (request, shipment, grams) VALUES (gen_random_uuid(), gen_random_uuid(), 1);
DO $$
BEGIN
    BEGIN
        INSERT INTO labels (request, shipment, grams) VALUES (gen_random_uuid(), gen_random_uuid(), 0);
        RAISE EXCEPTION 'Peso zero passou';
    EXCEPTION WHEN check_violation THEN
        NULL;
    END;
END $$;
ROLLBACK;
SQL
test "$(sql -c 'SELECT count(*) FROM labels')" = 0
dc up -d --build api
dc run --rm --build -T client bash /proof/rede.sh http://api:8080
test "$(sql -c 'SELECT count(*) FROM labels WHERE grams=501')" = 1

seen=$(dc run --rm -T client python3 /proof/race.py)
stored=$(sql -c 'SELECT request,shipment,grams,number FROM labels WHERE grams=750 ORDER BY shipment')
if [[ -z $seen || $seen != "$stored" ]]; then
    echo 'A etiqueta impressa diverge da linha persistida.' >&2
    exit 1
fi
test "$(sql -c 'SELECT count(*) FROM labels')" = 3
echo 'OK — restrição, rollback e concorrência'
export LAB_WINDOW=4
dc up -d --build partner gateway
bash scripts/faults.sh "$project"
test "$(sql -c 'SELECT count(*) FROM labels WHERE grams BETWEEN 801 AND 805')" = 5
echo 'OK — cinco remessas, cinco registros'
dc up -d --wait broker
bash scripts/messages.sh "$project"
test "$(sql -c 'SELECT count(*) FROM labels WHERE grams=905')" = 1
echo 'OK — uma emissão para duas entregas'
