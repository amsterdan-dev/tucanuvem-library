#!/bin/bash
set -euo pipefail
umask 077
url=https://localhost:8443
ficha=$((RANDOM * 10000 + RANDOM + 100))
rota=/orcamentos/$ficha
http() {
  curl -sS --cacert /run/secrets/certificado --connect-to localhost:8443:proxy:8443 \
    -b "$jar" -c "$jar" "$@"
}
entrar() {
  jar="/tmp/$1"
  touch "$jar"
  local oculto
  oculto=$(http -f "$url/entrar" | sed -n 's/.*__RequestVerificationToken" type="hidden" value="\([^"]*\)".*/\1/p')
  test -n "$oculto"
  printf %s "$(cat "/run/secrets/$1")" | http -f -o /dev/null \
    --data-urlencode senha@- --data-urlencode "__RequestVerificationToken=$oculto" \
    -d "nome=$1" "$url/entrar"
  token=$(http -f "$url/sessao" | sed -n 's/.*"token":"\([^"]*\)".*/\1/p')
  test -n "$token"
}
post() {
  http -f -H "X-CSRF: $token" -H 'Content-Type: application/json' \
    -d "$2" "$url$1"
}
entrar Clara
post "/orcamentos?numero=$ficha" '{"comprador":"Ipê","mensagens":["Três resmas e duas caixas de canetas","Centro"],"itens":[{"numero":1,"codigo":"P75-R","quantidade":3},{"numero":2,"codigo":"AZ-C","quantidade":2}],"bairro":"Centro","completo":true}'
foto=$(post "$rota/revisoes?revisao=1" '{}')
id=$(sed -n 's/^{"id":"\([^"]*\)".*/\1/p' <<< "$foto")
chave=$(sed -n 's/.*"chave":"\([^"]*\)".*/\1/p' <<< "$foto")
test -n "$id" && test -n "$chave"
corpo="{\"documento\":\"$id\",\"chave\":\"$chave\"}"
post "$rota/aprovacoes" "$corpo" > /dev/null
post "$rota/aprovacoes" "$corpo" | grep -q "\"documento\":\"$id\""
http -f "$url$rota/historico" | grep -q "\"documento\":\"$id\""
entrar Bia
test "$(http -o /dev/null -w '%{http_code}' "$url$rota")" = 404
echo "Ficha $ficha · aprovação recuperada e acesso isolado"
