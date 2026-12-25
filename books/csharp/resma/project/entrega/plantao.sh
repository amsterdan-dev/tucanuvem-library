#!/bin/bash
set -euo pipefail
umask 077
url=https://localhost:8443
destino=proxy
ficha=$((RANDOM * 10000 + RANDOM + 100))
if (($#)); then
  [[ $# == 2 && $1 =~ ^[1-9][0-9]*$ && $2 =~ ^[a-f0-9-]{36}$ ]] || exit 1
  ficha=$1
  destino=app
fi
rota=/orcamentos/$ficha
http() {
  curl -sS --cacert /run/secrets/certificado --connect-to "localhost:8443:$destino:8443" \
    -b "$jar" -c "$jar" "$@"
}
entrar() {
  jar="/tmp/$1"
  touch "$jar"
  local oculto
  oculto=$(http -f "$url/entrar" | sed -n 's/.*__RequestVerificationToken" type="hidden" value="\([^"]*\)".*/\1/p')
  test -n "$oculto"
  local senha
  senha=$(cat "/run/secrets/$1")
  test -n "$senha"
  printf %s "$senha" | http -f -o /dev/null \
    --data-urlencode senha@- --data-urlencode "__RequestVerificationToken=$oculto" \
    -d "nome=$1" "$url/entrar"
  token=$(http -f "$url/sessao" | sed -n 's/.*"token":"\([^"]*\)".*/\1/p')
  test -n "$token"
}
post() {
  http -f -H "X-CSRF: $token" -H 'Content-Type: application/json' \
    -d "$2" "$url$1"
}
comprovar() {
  http -f "$url$rota/historico" > /tmp/historia
  grep -Fq "\"recibo\":{\"id\":\"$1\"" /tmp/historia
  local centavos valor
  centavos=$(sed -n 's/.*"total":\([0-9]*\).*/\1/p' /tmp/historia)
  [[ $centavos == 13800 || $centavos == 14100 ]] || exit 1
  printf -v valor 'R$ %d,%02d' "$((centavos / 100))" "$((centavos % 100))"
  http -f "$url/mesa?id=$ficha" > /tmp/mesa
  grep -Fq "<small>$1</small>" /tmp/mesa
  grep -Fq "id=\"total\">$valor</strong>" /tmp/mesa
}
entrar Clara
if (($#)); then
  comprovar "$2"
  echo "Ficha $ficha · recibo lido na aplicação"
  exit 0
fi
post "/orcamentos?numero=$ficha" '{"comprador":"Ipê","mensagens":["Três resmas e duas caixas de canetas","Centro"],"itens":[{"numero":1,"codigo":"P75-R","quantidade":3},{"numero":2,"codigo":"AZ-C","quantidade":2}],"bairro":"Centro","completo":true}'
foto=$(post "$rota/revisoes?revisao=1" '{}')
id=$(sed -n 's/^{"id":"\([^"]*\)".*/\1/p' <<< "$foto")
chave=$(sed -n 's/.*"chave":"\([^"]*\)".*/\1/p' <<< "$foto")
test -n "$id"
test -n "$chave"
corpo="{\"documento\":\"$id\",\"chave\":\"$chave\"}"
for codigo in 201 200; do
  recebido=$(http -f -H "X-CSRF: $token" -H 'Content-Type: application/json' \
    -d "$corpo" -o "/tmp/$codigo" -w '%{http_code}' "$url$rota/aprovacoes")
  test "$recebido" = "$codigo"
  grep -Fq "\"documento\":\"$id\"" "/tmp/$codigo"
done
recibo=$(sed -n 's/^{"id":"\([^"]*\)".*/\1/p' /tmp/201)
test -n "$recibo"
grep -Fq "\"id\":\"$recibo\"" /tmp/200
comprovar "$recibo"
entrar Bia
test "$(http -o /dev/null -w '%{http_code}' "$url$rota")" = 404
echo "Ficha $ficha · recibo $recibo · 201, 200 e acesso isolado"
