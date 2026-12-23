#!/usr/bin/env bash
set -euo pipefail
n=$((10#$1))
hosts=minimal
if (( n >= 8 )); then hosts="minimal mvc"; fi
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
for host in $hosts; do
    touch "$dir/$host.log"
    ASPNETCORE_ENVIRONMENT=Development dotnet "$dir/app/Pauta.Api.dll" \
        --urls http://127.0.0.1:0 --Pauta:Host="$host" > "$dir/$host.log" 2>&1 &
    pid=$!
    base=
    for i in {1..250}; do
        base=$(sed -n 's/.*Now listening on: \(http:\/\/127\.0\.0\.1:[0-9]*\).*/\1/p' "$dir/$host.log")
        if [[ -n $base ]]; then break; fi
        sleep 0.1
    done
    [[ -n $base ]] || { cat "$dir/$host.log"; exit 1; }
    body=$dir/body
    headers=$dir/headers
    call() {
        local want=$1 method=$2 path=$3 got
        shift 3
        got=$(curl -sS --max-time 10 -D "$headers" -o "$body" -w '%{http_code}' \
            -X "$method" "$base$path" "$@")
        if [[ $want != "$got" ]]; then
            echo "$method $path — esperava $want, recebi $got" >&2
            exit 1
        fi
    }
    field() {
        awk -v k="$1:" 'tolower($1)==k {sub(/\r$/, "", $2); print $2}' "$headers"
    }
    post='{"title":"Fila parada","priority":"normal"}'
    call 201 POST /chamados --json "$post"
    path=$(field location)
    [[ $path == "/chamados/$(jq -er .id "$body")" ]]
    call 200 GET "$path"
    jq -e '.title=="Fila parada"' "$body" >/dev/null

    call 404 GET /chamados/0
    call 404 GET /chamados/abc
    call 204 PUT /chamados/42 --json "$post"
    call 200 GET /chamados/42
    jq -e '.title=="Fila parada"' "$body"
    if (( n>=5 )); then
        call 400 POST /chamados --json '{"title":'
        call 415 POST /chamados -H 'Content-Type: text/plain' -d texto
        call 422 POST /chamados --json '{"title":" ","priority":"alta"}'
        jq -e '(.errors.title | length)>0 and (.errors.priority | length)>0' "$body"
        call 400 POST /chamados --json '{"id":4,"priority":"normal","title":"boa"}'
    fi
    if (( n>=6 )); then
        call 500 GET /laboratorio/falha
        test -n "$(field x-pauta-id)"
        test "$(field x-pauta-id)" = "$(jq -er .requestId "$body")"
        jq -e '.status==500 and .requestId and (has("exception")|not)' "$body"
        call 404 GET /chamados/0
        jq -e '.code=="chamado_ausente"' "$body"
    fi
    if (( n>=7 )); then
        call 401 POST "$path/encerramento"
        call 200 POST /laboratorio/sessoes/leitor
        reader=$(jq -er .accessToken "$body")
        call 403 POST "$path/encerramento" -H "Authorization: Bearer $reader"
        call 200 POST /laboratorio/sessoes/supervisor
        boss=$(jq -er .accessToken "$body")
        call 204 POST "$path/encerramento" -H "Authorization: Bearer $boss"
        call 200 GET "$path"
        jq -e '.closed==true' "$body" >/dev/null
        call 409 PUT "$path" --json "$post"

    fi
    if (( n>=9 )); then
        call 201 POST /chamados --json "$post"
        expected=endpoint
        if [[ $host == mvc ]]; then expected=action; fi
        test "$(field x-pauta-filtro)" = "$expected"
        good=$(field x-pauta-id)
        test -n "$good"
        call 422 POST /chamados --json '{"title":" ","priority":"normal"}'
        test "$(field x-pauta-filtro)" = "$expected"
        rejected=$(field x-pauta-id)
        [[ -n $rejected && $rejected != "$good" ]]
        call 400 POST /chamados --json '{"title":'
        test -z "$(field x-pauta-filtro)"
        malformed=$(field x-pauta-id)
        [[ -n $malformed && $malformed != "$good" && $malformed != "$rejected" ]]
        echo "Filtro $expected — três tentativas, duas passagens, uma recusa de campos."
    fi
    echo "OK — $host"
    stop
done
