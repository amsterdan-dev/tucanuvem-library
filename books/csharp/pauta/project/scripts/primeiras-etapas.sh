#!/usr/bin/env bash
set -euo pipefail
stage=$1
tmp=$(mktemp -d)
dotnet build src/Pauta.Api -warnaserror -o "$tmp/app"
touch "$tmp/server.log"
dotnet "$tmp/app/Pauta.Api.dll" --urls http://127.0.0.1:0 > "$tmp/server.log" 2>&1 &
pid=$!
trap 'kill "$pid" 2>/dev/null || :; wait "$pid" 2>/dev/null || :; rm -r -- "$tmp"' EXIT
for i in {1..200}; do
    base=$(sed -n 's/.*Now listening on: \(http:\/\/127\.0\.0\.1:[0-9]*\).*/\1/p' "$tmp/server.log")
    [[ -n $base ]] && break
    sleep 0.1
done
[[ -n $base ]] || { cat "$tmp/server.log";exit 1; }
url=$base/chamados/42
get() { curl -fsS -D "$tmp/$1" "$url" > "$tmp/body"; }
header() { awk -v key="$2:" 'tolower($1)==key {sub(/\r$/, "", $2); print $2}' "$tmp/$1"; }
put() {
    local code
    code=$(curl -sS -o /dev/null -w '%{http_code}' -X PUT "$url" --json "$1")
    test "$code" = 204
}
get a
get b
jq -e '.priority=="normal" and .title=="Erro ao imprmir"' "$tmp/body"
test "$(curl -s -o /dev/null -w '%{http_code}' "$base/chamados/43")" = 404
test "$(curl -s -o /dev/null -w '%{http_code}' -X POST "$url")" = 405
if [[ $stage != 01 ]]; then
    id=$(header a x-pauta-id)
    test -n "$id"
    grep -F "Entrada $id GET rota /chamados/42" "$tmp/server.log"
    grep -F "Saída $id HTTP 200" "$tmp/server.log"
    grep -F 'rota sem rota' "$tmp/server.log" | head -2
fi
if [[ $stage == 03 ]]; then
    stamp=$(header a x-escopo)
    test -n "$stamp"
    test "$stamp" = "$(header a x-escopo-leitor)"
    test "$stamp" != "$(header b x-escopo)"
    readers=$(header a x-leitores)
    test "${readers%,*}" != "${readers#*,}"
    grep -F "Fim do escopo $stamp" "$tmp/server.log"
fi
put '{"title":"Erro ao imprmir","priority":"urgente"}'
get after
jq -e '.priority=="urgente"' "$tmp/body"
put '{"title":"Erro ao imprimir","priority":"normal"}'
get last
jq -e '.priority=="normal" and .title=="Erro ao imprimir"' "$tmp/body"
echo "Etapa $stage OK. A perda foi reproduzida."
