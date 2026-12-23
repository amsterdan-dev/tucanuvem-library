#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."
dir=$(mktemp -d)
pid=
stop() {
    if [[ -n $pid ]]; then
        kill "$pid" 2>/dev/null || :
        wait "$pid" 2>/dev/null || :
        pid=
    fi
}
trap 'stop; rm -r -- "$dir"' EXIT
dotnet build src/Pauta.Api -warnaserror -o "$dir/app"
for host in minimal mvc; do
    echo "Testando $host"
    touch "$dir/$host.log"
    ConnectionStrings__Pauta='' ASPNETCORE_ENVIRONMENT=Development dotnet "$dir/app/Pauta.Api.dll" \
        --urls http://127.0.0.1:0 --Pauta:Host="$host" > "$dir/$host.log" 2>&1 &
    pid=$!
    base=
    for i in {1..250}; do
        base=$(sed -n 's/.*Now listening on: \(http:\/\/127\.0\.0\.1:[0-9]*\).*/\1/p' "$dir/$host.log")
        if [[ -n $base ]]; then break; fi
        sleep 0.1
    done
    [[ -n $base ]] || { cat "$dir/$host.log"; exit 1; }
    python3 scripts/cliente.py "$base"
    bash scripts/http.sh "$base" "$host"
    echo "OK — $host"
    stop
done
