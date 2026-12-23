#!/usr/bin/env bash
set -euo pipefail
base=${1:?Informe a URL do servidor de teste}
dir=$(mktemp -d)
trap 'rm -r -- "$dir"' EXIT
body=$dir/body
headers=$dir/headers
call() {
    local want=$1 method=$2 path=$3 got
    shift 3
    : > "$body"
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
trace=$(field x-pauta-filtro)
case ${2:-} in
    minimal) test "$trace" = endpoint ;;
    mvc) test "$trace" = action ;;
    "") [[ $trace == endpoint || $trace == action ]] ;;
    *) echo "Informe minimal ou mvc." >&2; exit 2 ;;
esac
first_id=$(field x-pauta-id)
test -n "$first_id"
[[ $path == "/chamados/$(jq -er .id "$body")" ]]
call 200 GET "$path"
jq -e '.title=="Fila parada" and .closed==false' "$body" >/dev/null
call 400 POST /chamados --json '{"title":'
test -z "$(field x-pauta-filtro)"
bad_id=$(field x-pauta-id)
[[ -n $bad_id && $bad_id != "$first_id" ]]
call 415 POST /chamados -H 'Content-Type: text/plain' -d texto
call 422 POST /chamados --json '{"title":" ","priority":"alta"}'
test "$(field x-pauta-filtro)" = "$trace"
rejected_id=$(field x-pauta-id)
[[ -n $rejected_id && $rejected_id != "$first_id" && $rejected_id != "$bad_id" ]]
jq -e '
    def mensagens: type=="array" and length>0 and all(.[]; type=="string" and length>0);
    (.errors.title | mensagens) and (.errors.priority | mensagens)
' "$body" >/dev/null || {
    echo "422 incompleto. Confira errors.title e errors.priority." >&2
    exit 1
}
nul='{"title":"A\u0000B","priority":"normal"}'
call 422 POST /chamados --json "$nul"
jq -e '(.errors.title | length)>0 and (.errors | length == 1)' "$body" >/dev/null
call 500 GET /laboratorio/falha
failure_id=$(field x-pauta-id)
[[ -n $failure_id && $failure_id == "$(jq -er .requestId "$body")" ]]
call 404 GET /chamados/0
jq -e '.code=="chamado_ausente"' "$body" >/dev/null
call 200 GET "/chamados?after=${path##*/}"
jq -e '.items==[] and .next==null' "$body" >/dev/null
call 200 GET "$path"
cp "$body" "$dir/open"
openTag=$(field etag)
still_open() {
    call 200 GET "$path"
    cmp "$dir/open" "$body"
    test "$(field etag)" = "$openTag"
}
call 401 POST "$path/encerramento"
still_open
call 200 POST /laboratorio/sessoes/leitor
reader=$(jq -er .accessToken "$body")
call 403 POST "$path/encerramento" -H "Authorization: Bearer $reader"
still_open
call 200 POST /laboratorio/sessoes/supervisor
boss=$(jq -er .accessToken "$body")
call 204 POST "$path/encerramento" -H "Authorization: Bearer $boss"
call 200 GET "$path"
jq -e '.closed==true' "$body" >/dev/null
closedTag=$(field etag)
[[ -n $openTag && $closedTag != "$openTag" ]]
cp "$body" "$dir/closed"
call 204 POST "$path/encerramento" -H "Authorization: Bearer $boss"
call 200 GET "$path"
[[ -n $closedTag && $(field etag) == "$closedTag" ]]
jq -e '.closed==true' "$body" >/dev/null
call 409 PUT "$path" --json "$post" -H "If-Match: $closedTag"
call 200 GET "$path"
test "$(field etag)" = "$closedTag"
cmp "$dir/closed" "$body"

call 200 GET '/chamados?limit=1'
cursor=$(jq -er 'select((.items | length)==1 and .next==.items[0].id) | .next' "$body")
call 201 POST /chamados --json '{"title":"Novo","priority":"urgente"}'
new_id=$(jq -er .id "$body")
call 200 GET "/chamados?after=$cursor&limit=2"
jq -e --argjson ids "[${path##*/},$new_id]" \
    '([.items[].id]==$ids) and .next==null' "$body" >/dev/null
call 200 GET '/chamados?priority=urgente'
jq -e --argjson id "$new_id" '([.items[].id]==[$id]) and .items[0].priority=="urgente"' "$body" >/dev/null
call 200 GET '/chamados?after=2147483647'
jq -e '.items==[] and .next==null' "$body" >/dev/null
call 400 GET '/chamados?priority=normal&priority=urgente'
call 400 GET '/chamados?priority='
call 400 GET '/chamados?after='
call 400 GET '/chamados?limit='
call 400 GET '/chamados?limit=1&limit=1'
call 400 GET '/chamados?after=0&after=2'
call 400 GET '/chamados?limit=0'
call 400 GET '/chamados?after=abc'

ana='{"title":"Erro ao imprmir","priority":"urgente"}'
bruno='{"title":"Erro ao imprimir","priority":"normal"}'
both='{"title":"Erro ao imprimir","priority":"urgente"}'
url=/chamados/42
call 200 GET "$url"
a=$(field etag)
call 200 GET "$url"
b=$(field etag)
[[ -n $a && $a == "$b" ]]
cp "$body" "$dir/unmodified"
call 422 PUT "$url" -H "If-Match: $a" --json "$nul"
jq -e '(.errors.title | length)>0 and (.errors | length == 1)' "$body" >/dev/null
call 200 GET "$url"
test "$(field etag)" = "$a"
cmp "$body" "$dir/unmodified"
call 400 GET "$url" -H 'If-Match: sem-aspas'
call 400 GET "$url" -H 'If-None-Match: sem-aspas'
call 400 GET "$url" -H 'If-Match: *, "outra"'
call 400 PUT "$url" --json "$ana" -H "If-Match: $a" -H 'If-None-Match: sem-aspas'
call 400 PUT "$url" --json "$ana" -H "If-Match: $a" -H 'If-None-Match: *, "outra"'
call 412 GET "$url" -H "If-Match: W/$a"
call 412 GET "$url" -H 'If-Match: "outra"' -H 'If-None-Match: *'
call 200 GET "$url" -H 'If-Match: *'
call 304 GET "$url" -H "If-Match: $a" -H "If-None-Match: W/$a"
test ! -s "$body"
call 412 PUT "$url" --json "$ana" -H "If-Match: $a" -H 'If-None-Match: *'
call 412 PUT "$url" --json "$ana" -H "If-Match: $a" -H "If-None-Match: W/$a"
call 200 GET "$url"
test "$(field etag)" = "$a"
cmp "$body" "$dir/unmodified"
call 304 GET "$url" -H "If-None-Match: W/$a"
test ! -s "$body"
call 428 PUT "$url" --json "$ana"
[[ $(field cache-control) == no-store ]]
call 400 PUT "$url" -H 'If-Match: *' --json "$ana"
call 400 PUT "$url" -H 'If-Match: sem-aspas' --json "$ana"
call 412 PUT "$url" -H "If-Match: W/$a" --json "$ana"
call 204 PUT "$url" -H "If-Match: $a" --json "$ana"
test ! -s "$body"
test -z "$(field etag)"
call 200 GET "$url"
tag=$(field etag)
[[ -n $tag && $tag != "$b" ]]
cp "$body" "$dir/ana"
call 412 PUT "$url" -H "If-Match: $b" --json "$bruno"
call 200 GET "$url"
test "$(field etag)" = "$tag"
cmp "$body" "$dir/ana"
jq -e '.priority=="urgente" and .title=="Erro ao imprmir"' "$body" >/dev/null
call 204 PUT "$url" -H "If-Match: $b, $tag" -H "If-None-Match: W/$b" --json "$both"
call 200 GET "$url"
jq -e '.priority=="urgente" and .title=="Erro ao imprimir"' "$body" >/dev/null
tag=$(field etag)
race() {
    curl -sS --max-time 10 -o /dev/null -w '%{http_code}' -X PUT "$base$url" \
        -H "If-Match: $tag" --json "$1" > "$dir/$2"
}
race "$ana" a & p=$!
race "$bruno" b & q=$!
wait "$p"
wait "$q"
case "$(cat "$dir/a") $(cat "$dir/b")" in
    '204 412') winner=$ana ;;
    '412 204') winner=$bruno ;;
    *) echo "A disputa não teve um único vencedor." >&2; exit 1 ;;
esac
call 200 GET "$url"
jq -e --argjson x "$winner" '.title==$x.title and .priority==$x.priority' "$body" >/dev/null
echo 'OK — um 204, um 412 e o conteúdo do vencedor.'

key=$(cat /proc/sys/kernel/random/uuid)
call 400 POST /chamados --json "$post" -H 'Idempotency-Key: abc'
call 201 POST /chamados --json "$post" -H "Idempotency-Key: $key"
first=$(field location)
cp "$body" "$dir/receipt"
call 201 POST /chamados --json "$post" -H "Idempotency-Key: $key"
test "$(field location)" = "$first"
cmp "$body" "$dir/receipt"
call 200 GET "$first"
saved_tag=$(field etag)
test -n "$saved_tag"
for different in '{"title":"Fila parada","priority":"urgente"}' '{"title":"Fila nova","priority":"normal"}'; do
    call 409 POST /chamados --json "$different" -H "Idempotency-Key: $key"
    call 200 GET "$first"
    test "$(field etag)" = "$saved_tag"
    cmp "$body" "$dir/receipt"
done
call 201 POST /chamados --json "$post" -H "Idempotency-Key: $key"
test "$(field location)" = "$first"
cmp "$body" "$dir/receipt"
call 204 PUT "$first" --json "$both" -H "If-Match: $saved_tag"
call 200 GET "$first"
updated=$(field etag)
[[ -n $updated && $updated != "$saved_tag" ]]
jq -e --argjson x "$both" '.title==$x.title and .priority==$x.priority' "$body" >/dev/null
cp "$body" "$dir/edited"
call 201 POST /chamados --json "$post" -H "Idempotency-Key: $key"
test "$(field location)" = "$first"
cmp "$body" "$dir/receipt"
call 200 GET "$first"
test "$(field etag)" = "$updated"
cmp "$body" "$dir/edited"
call 200 GET "/chamados?after=$new_id"
jq -e --argjson id "${first##*/}" '([.items[].id]==[$id]) and .next==null' "$body" >/dev/null
echo 'OK — repetição recuperou o mesmo recibo.'

deadline=$((SECONDS + 6))
curl -s --max-time 2 "$base/laboratorio/relatorio?ms=10000" -o /dev/null &
slow=$!
for i in {1..40}; do
    if (( SECONDS >= deadline )); then break; fi
    if [[ $(curl --max-time 1 -fsS "$base/laboratorio/ocupado") == true ]]; then break; fi
    sleep 0.03
done
busy=
for i in {1..30}; do
    if (( SECONDS >= deadline )); then break; fi
    status=$(curl --max-time 1 -sS -o /dev/null -w '%{http_code}' "$base/laboratorio/relatorio?ms=0")
    if [[ $status == 429 ]]; then busy=yes; break; fi
    sleep 0.03
done
test "$busy" = yes
exit_code=0
wait "$slow" || exit_code=$?
test "$exit_code" = 28
for i in {1..40}; do
    if (( SECONDS >= deadline )); then break; fi
    status=$(curl --max-time 1 -sS -o /dev/null -w '%{http_code}' "$base/laboratorio/relatorio?ms=0")
    if [[ $status == 200 ]]; then break; fi
    sleep 0.05
done
if [[ $status != 200 ]] || (( SECONDS >= deadline )); then
    echo "A vaga não voltou dentro do prazo do ensaio." >&2
    exit 1
fi
echo 'OK — 429 durante o trabalho, vaga livre após cancelamento.'

call 200 GET /openapi/v1.json
jq -e '
  .paths as $p |
  $p["/chamados"].post.responses["201"].headers.Location and
  $p["/chamados/{id}"].get.responses["200"].headers.ETag and
  $p["/chamados/{id}"].get.responses["412"] and
  ($p["/chamados/{id}"].get.parameters | any(.name=="If-Match" and (.required|not))) and
  ($p["/chamados/{id}"].put.parameters | any(.name=="If-None-Match" and (.required|not))) and
  $p["/chamados/{id}"].put.responses["412"] and
  $p["/chamados/{id}"].put.responses["428"] and
  ($p["/chamados/{id}"].put.parameters | any(.name=="If-Match" and .required)) and
  ($p["/chamados/{id}/encerramento"].post.security[0] | has("Bearer")) and
  (.components.securitySchemes.Bearer | .type=="http" and .scheme=="bearer") and
  ($p | keys == ["/chamados", "/chamados/{id}", "/chamados/{id}/encerramento"])
' "$body" >/dev/null || {
    echo "Confira caminhos, respostas, cabeçalhos e autenticação em /openapi/v1.json." >&2
    exit 1
}
call 200 GET /chamados/42
jq -e '.summary | startswith("#42")' "$body" >/dev/null
echo 'OK — documento e resposta verificados.'
