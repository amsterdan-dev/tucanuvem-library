#!/usr/bin/env bash
set -euo pipefail
base=http://api:8080
curl -fsS --retry 15 --retry-delay 1 --retry-connrefused --max-time 5 "$base/pronto" |
    jq -e '.servico == "oficina"'

post() {
    local url=$1 expected=$2 body=${3:-} code
    code=$(curl -sS --max-time 8 -H 'Content-Type: application/json' \
        -o /tmp/reply -w '%{http_code}' -d "$body" "$base$url")
    echo "$url $code"
    test "$code" = "$expected"
}

post /atendimentos 201 '{"servico":"Correia","centavos":18000}'
id=$(jq -er .id /tmp/reply)
path=/atendimentos/$id
old=$(jq -nc --arg id "$id" '{referencia:$id,edicao:1,codigo:"AUT"}')
new=$(jq -nc --arg id "$id" '{referencia:$id,edicao:2,codigo:"AUT"}')
post "$path/pareceres" 200 "$old"
post "$path/revisoes" 200 '{"versao":1,"servico":"Tensor","centavos":18500}'
ficha() {
    curl -fsS --max-time 8 "$base$path" |
        jq -e --arg id "$id" '.id==$id and .servico=="Tensor" and .centavos==18500 and .versao==2'
}
ficha
post "$path/aceites" 400 '{}'
post "$path/revisoes" 400 '{"versao":0,"servico":"Bomba","centavos":40000}'
post "$path/pareceres" 409 "$old"
post "$path/aceites" 409 '{"versao":1}'
ficha
post "$path/aceites" 200 '{"versao":2}'
jq -e '.aceita and (.coberta | not) and (.liberada | not)' /tmp/reply
post "$path/revisoes" 400 '{"versao":2,"servico":"Correia\u0000 e tensor","centavos":18500}'
ficha
curl -fsS --max-time 8 "$base$path" |
    jq -e '.aceita and (.coberta | not) and (.liberada | not)'
post "$path/pareceres" 200 "$new"
post "$path/pareceres" 200 "$new"
jq -e '.liberada and .versao == 2' /tmp/reply
post "$path/revisoes" 409 '{"versao":2,"servico":"Filtro","centavos":4200}'
ficha
curl -fsS --max-time 8 "$base/painel" | jq -e 'length == 0'
post /painel/atualizacoes 200
jq -e '.novos == 1' /tmp/reply
post /painel/atualizacoes 200
jq -e '.novos == 0' /tmp/reply
curl -fsS --max-time 8 "$base/painel" |
    jq -e --arg id "$id" 'length == 1 and .[0].ordem == $id and .[0].versao == 2'
echo 'Somente a versão 2 foi liberada, uma vez.'
