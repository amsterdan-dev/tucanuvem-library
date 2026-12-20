#!/usr/bin/env bash
set -euo pipefail
work=$(mktemp -d)
trap 'rm -r -- "$work"' EXIT
a=http://minimal:8080
b=http://mvc:8080
for host in "$a" "$b"; do
    curl -fsS --retry 30 --retry-all-errors --retry-delay 1 \
        "$host/chamados/42" -o /dev/null
    test "$(curl -sS -w '%{http_code}' -o /dev/null -X POST \
        "$host/laboratorio/sessoes/supervisor")" = 404
done
key=$(cat /proc/sys/kernel/random/uuid)
post='{"title":"Impressora","priority":"normal"}'
create() {
    curl -sS --max-time 15 -D "$work/$2.h" -w '%{http_code}' -o "$work/$2.json" \
        "$1/chamados" --json "$post" -H "Idempotency-Key: $key" > "$work/$2.code"
    test "$(cat "$work/$2.code")" = 201
}
create "$a" a & p=$!
create "$b" b & q=$!
wait "$p"
wait "$q"
cmp "$work/a.json" "$work/b.json"
id=$(jq -er .id "$work/a.json")
path=/chamados/$id
for reply in a b; do
    grep -iq "^Location: $path[[:space:]]*$" "$work/$reply.h"
done
echo "OK — criação simultânea devolveu o mesmo chamado $id."

read_tag() {
    curl -fsS -D - -o "$work/last" "$1$path" |
        awk 'tolower($1)=="etag:" {sub(/\r$/, "", $2); print $2}'
}
tag=$(read_tag "$a")
[[ -n $tag && $tag == "$(read_tag "$b")" ]]
cmp "$work/a.json" "$work/last"
nul='{"title":"A\u0000B","priority":"normal"}'
for host in "$a" "$b"; do
    for verb in POST PUT; do
        target=/chamados
        if [[ $verb == PUT ]]; then target=$path; fi
        code=$(curl -sS --max-time 15 -o "$work/problem" -w '%{http_code}' \
            -X "$verb" "$host$target" --json "$nul" -H "If-Match: $tag")
        if [[ $code != 422 ]]; then
            echo "$verb com NUL em $host retornou $code. Esperava 422." >&2
            exit 1
        fi
        jq -e '.errors.title and (.errors | length == 1)' "$work/problem" >/dev/null
        test "$(read_tag "$host")" = "$tag"
        cmp "$work/a.json" "$work/last"
    done
    curl -fsS "$host/chamados?after=$id" | jq -e '.items==[]' >/dev/null
done
echo "OK — título com NUL recusado nas duas APIs, sem criar ou editar."
ana='{"title":"Impressora","priority":"urgente"}'
bruno='{"title":"Impressora B","priority":"normal"}'
put() {
    curl -sS --max-time 15 -o /dev/null -w '%{http_code}' -X PUT \
        "$1$path" -H "If-Match: $tag" --json "$2"
}
put "$a" "$ana" > "$work/left" & p=$!
put "$b" "$bruno" > "$work/right" & q=$!
wait "$p"
wait "$q"
case "$(cat "$work/left") $(cat "$work/right")" in
    '204 412') winner=$ana ;;
    '412 204') winner=$bruno ;;
    *) echo "Duas instâncias aceitaram a mesma versão ou houve erro." >&2; exit 1 ;;
esac
for host in "$a" "$b"; do
    current=$(read_tag "$host")
    [[ -n $current && $current != "$tag" ]]
    jq -e --argjson x "$winner" '.title==$x.title and .priority==$x.priority' "$work/last" >/dev/null
    test "$(curl -sS -o /dev/null -w '%{http_code}' "$host$path" -H "If-None-Match: $current")" = 304
    test "$(put "$host" "$post")" = 412
    test "$(read_tag "$host")" = "$current"
    jq -e --argjson x "$winner" '.title==$x.title and .priority==$x.priority' "$work/last" >/dev/null
    test "$(curl -sS -o /dev/null -w '%{http_code}' -X POST "$host$path/encerramento")" = 401
    curl -fsS "$host/chamados?after=$((id-1))&limit=1" |
        jq -e --argjson id "$id" '.items[0].id==$id and .next==null' >/dev/null
done
saved=$(read_tag "$a")
test "$saved" = "$(read_tag "$b")"
cp "$work/last" "$work/edited.json"
verify_saved() {
    local host
    for host in "$a" "$b"; do
        test "$(read_tag "$host")" = "$saved"
        cmp "$work/edited.json" "$work/last"
        jq -e --argjson x "$winner" --argjson id "$id" \
            '.id==$id and .title==$x.title and .priority==$x.priority' "$work/last" >/dev/null
    done
}
create "$b" replay
grep -iq "^Location: $path[[:space:]]*$" "$work/replay.h"
cmp "$work/a.json" "$work/replay.json"
verify_saved
for host in "$a" "$b"; do
    for changed in "$ana" "$bruno"; do
        status=$(curl -sS -o /dev/null -w '%{http_code}' "$host/chamados" --json "$changed" \
            -H "Idempotency-Key: $key")
        if [[ $status != 409 ]]; then
            echo "A chave aceitou outro pedido ou falhou com HTTP $status." >&2
            exit 1
        fi
        verify_saved
    done
    create "$host" repeated
    grep -iq "^Location: $path[[:space:]]*$" "$work/repeated.h"
    cmp "$work/a.json" "$work/repeated.json"
    verify_saved
    curl -fsS "$host/chamados?after=$id" | jq -e '.items==[]' >/dev/null
done
echo "OK — recibo original e edição preservada nos dois servidores."
echo "OK — duas instâncias, um 204, um 412 e o mesmo vencedor."

# Apenas neste laboratório, um terceiro processo isolado pode emitir a identidade.
(
    cd "$work"
    cp /origem/global.json .
    mkdir api
    cp /origem/api/*.cs /origem/api/*.csproj api/
    dotnet build api -o app -warnaserror
    ASPNETCORE_ENVIRONMENT=Development dotnet app/Pauta.Api.dll \
        --urls http://127.0.0.1:5097 > servidor.log 2>&1 &
    pid=$!
    trap 'kill "$pid" 2>/dev/null || :; wait "$pid" || :' EXIT
    local_api=http://127.0.0.1:5097
    curl -fsS --retry-connrefused --retry 20 --retry-delay 1 "$local_api$path" -o /dev/null
    boss=$(curl -fsS -X POST "$local_api/laboratorio/sessoes/supervisor" | jq -er .accessToken)
    close() {
        test "$(curl -sS -o /dev/null -w '%{http_code}' -X POST "$local_api$path/encerramento" \
            -H "Authorization: Bearer $boss")" = 204
    }
    close
    closed=$(read_tag "$a")
    [[ -n $closed && $closed != "$saved" ]]
    jq -e --slurpfile old edited.json '. == ($old[0] | .closed = true)' last >/dev/null
    close
    if [[ $(read_tag "$b") != "$closed" ]]; then
        echo "A repetição do encerramento trocou a versão." >&2
        exit 1
    fi
    jq -e --slurpfile old edited.json '. == ($old[0] | .closed = true)' last >/dev/null
)
echo "OK — dois encerramentos autorizados e uma única mudança de versão."
