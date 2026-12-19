#!/usr/bin/env bash
# Executado pela bancada descartável de test-web.sh. Não monte o socket no cliente.
set -euo pipefail
cd "$(dirname "$0")/.."
export LC_ALL=C
compose=(docker compose -p "${1:?Use ./m api}" -f docker-compose.yml -f compose.test.yaml)
backend=$("${compose[@]}" ps -q backend)
coproc CLIENT {
    docker run --rm -i --network "container:$backend" --user "$(id -u):$(id -g)" \
        -v "$PWD/scripts/test-checkpoint.py:/probe.py:ro" -e MYMEETINGS_DB_PASSWORD \
        -e MYMEETINGS_BASE_URL=http://127.0.0.1:5000 python:3.13-slim python -u /probe.py
}
pid=$CLIENT_PID
exec 3<&"${CLIENT[0]}" 4>&"${CLIENT[1]}"
while IFS= read -r request <&3; do
    case "$request" in
        "query "*)
            result=$("${compose[@]}" exec -T mymeetingsdb sh -ec \
                'exec psql -XAt -v ON_ERROR_STOP=1 -U "$POSTGRES_USER" -d "$POSTGRES_DB"' \
                <<< "${request#query }") ;;
        console) result=$("${compose[@]}" logs --no-color backend migrator) ;;
        disk) result=$("${compose[@]}" exec -T backend sh -ec 'find /app/logs -type f -exec cat {} +') ;;
        *) echo 'Pedido de diagnóstico inválido.' >&2; exit 1 ;;
    esac
    printf '%s\n%s' "${#result}" "$result" >&4
done
wait "$pid"
