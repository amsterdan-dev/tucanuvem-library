#!/usr/bin/env bash
set -euo pipefail
base=http://api:8080
curl -fsS --retry 18 --retry-delay 1 --retry-connrefused --max-time 5 "$base/pronto" |
    jq -e '.servico == "reembolsos"'

post() {
    local codigo=$1 pessoa=$2 esperado=$3 status
    status=$(curl -sS --max-time 8 -X POST -H "X-Operador: $pessoa" \
        -o /tmp/resposta -w '%{http_code}' "$base/despesas/$codigo/reembolsos")
    echo "$codigo $status"
    test "$status" = "$esperado"
}

comprovante() {
    local pessoa=$1 codigo=$2 esperado=$3
    local -a via
    curl -fsS --max-time 8 -H "X-Operador: $pessoa" -o /tmp/via \
        "$base/meus-reembolsos/$codigo/comprovante"
    mapfile -t via </tmp/via
    test "${#via[@]}" = 1
    test "${via[0]}" = "$esperado"
}

post 41 "" 401
post 41 rui 403
post 41 lia 200
jq -e '.centavos == 4280' /tmp/resposta
printf '%s\n' '{"despesa":41}' '{"despesa":43}' >"/tmp/turno A.jsonl"
rc=0
dotnet Lote.dll lia "/tmp/turno A.jsonl" >/tmp/saida || rc=$?
test "$rc" = 3
mapfile -t linhas </tmp/saida
test "${#linhas[@]}" = 2
test "${linhas[0]}" = '1 41 Repetido'
test "${linhas[1]}" = '2 43 Registrado'
post 43 lia 409
post 42 rui 200
jq -e '.codigo==42 and .centavos==15500' /tmp/resposta
post 42 rui 409
curl -fsS --max-time 8 -H 'X-Operador: rui' "$base/meus-reembolsos" |
    jq -e 'map([.codigo,.centavos,.canal]) == [[42,15500,"Http"]]'
comprovante rui 42 'Despesa 42 | R$ 155,00'
test "$(curl -sS --max-time 8 -o /dev/null -w '%{http_code}' -H 'X-Operador: lia' \
    "$base/meus-reembolsos/42/comprovante")" = 404
curl -fsS -H 'X-Operador: lia' "$base/meus-reembolsos" |
    jq -e 'map([.codigo,.centavos,.canal]) == [[41,4280,"Http"],[43,870,"Arquivo"]]'
test "$(sqlite3 -readonly "$ArquivoReembolsos" \
    'SELECT operador,canal FROM auditoria WHERE codigo=42')" = 'rui|Http'
comprovante lia 41 'Despesa 41 | R$ 42,80'
comprovante lia 43 'Despesa 43 | R$ 8,70'
echo 'Uma vez por despesa, nas duas direções.'
