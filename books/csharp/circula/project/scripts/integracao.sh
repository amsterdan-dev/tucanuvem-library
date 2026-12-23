#!/usr/bin/env bash
set -euo pipefail

# O SDK escreve na cópia. A pasta /fonte é somente para leitura.
work=$(mktemp -d)
pids=()
cleanup() {
    for pid in "${pids[@]}"; do kill "$pid" 2>/dev/null || true; done
    for pid in "${pids[@]}"; do wait "$pid" || true; done
    rm -r -- "$work"
}
trap cleanup EXIT
trap 'exit 130' INT TERM
cd /fonte
tar --exclude=bin --exclude=obj -cf - global.json dotnet-tools.json Circula.slnx \
    src tests scripts | tar -xf - -C "$work"
cd "$work"

READ_TOKEN=$(dotnet user-jwts create --project src/Circula.Api --name reader --audience circula-local --output token)
WRITE_TOKEN=$(dotnet user-jwts create --project src/Circula.Api --name librarian --role librarian --audience circula-local --output token)
export READ_TOKEN WRITE_TOKEN
dotnet tool restore
dotnet build Circula.slnx -warnaserror
dotnet test Circula.slnx --no-build
dotnet ef migrations has-pending-model-changes --project src/Circula.Infrastructure --startup-project src/Circula.Api --no-build
dotnet ef database update --project src/Circula.Infrastructure --startup-project src/Circula.Api --no-build

start() {
    local log="$work/$1.log" pid url i
    touch "$log"
    (
        cd src/Circula.Api
        exec dotnet bin/Debug/net10.0/Circula.Api.dll --urls http://127.0.0.1:0
    ) >"$log" 2>&1 &
    pid=$!
    pids+=("$pid")
    for ((i=0; i<240; i++)); do
        kill -0 "$pid" 2>/dev/null || break
        url=$(sed -n 's/.*Now listening on: \(http:\/\/127\.0\.0\.1:[0-9]*\).*/\1/p' "$log" | head -1)
        if [[ -n $url ]] && curl -fs --max-time 2 "$url/health/live" >/dev/null; then
            printf -v "$1" '%s' "$url"
            return
        fi
        sleep 0.25
    done
    echo "O servidor $1 não iniciou. Confira a configuração do capítulo 15." >&2
    return 1
}
start BASE
start SECOND_BASE
export BASE SECOND_BASE
for url in "$BASE" "$SECOND_BASE"; do
    # O primeiro acesso ao banco pode ficar pronto depois de /health/live.
    ready=$(curl -fsS --retry 8 --retry-delay 1 --retry-max-time 30 --max-time 15 \
        -o /dev/null -w '%{http_code}' "$url/health/ready")
    test "$ready" = 200
    anonymous=$(curl -sS --max-time 15 -o /dev/null -w '%{http_code}' "$url/openapi/v1.json")
    if [[ $anonymous != 401 ]]; then
        echo "OpenAPI sem credencial esperava HTTP 401, recebi $anonymous" >&2
        exit 1
    fi
    curl -fsS --max-time 15 -H "Authorization: Bearer $READ_TOKEN" "$url/openapi/v1.json" |
        jq -e '
            .components.securitySchemes.Bearer.scheme == "bearer"
            and (.paths["/books"].post.security | any(has("Bearer")))
            and (.paths["/books"].post.responses | has("401") and has("403"))
            and (.paths["/health/live"].get.security == null)
        ' > /dev/null
done
echo 'OK — contrato OpenAPI nas duas instâncias.'
bash scripts/smoke.sh
bash scripts/smoke.sh
for repetido in "$BASE" "$BASE/"; do
    if SECOND_BASE="$repetido" bash scripts/smoke.sh 2>"$work/guard"; then exit 1; fi
    grep -q 'endereços distintos' "$work/guard"
done
echo 'OK — duas rodadas e recusa de endereço duplicado.'
dotnet run --file scripts/Relogio.cs
