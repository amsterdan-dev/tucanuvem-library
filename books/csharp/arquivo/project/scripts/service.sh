#!/usr/bin/env bash
set -euo pipefail
umask 077
authority=https://issuer:8443/realms/arquivo
echo 'Aguardando a descoberta do provedor local'
curl -fs --cacert /exchange/issuer.crt --max-time 4 \
    --retry 359 --retry-all-errors --retry-delay 1 --retry-max-time 360 \
    -o /tmp/discovery "$authority/.well-known/openid-configuration" ||
    { echo 'Provedor indisponível. Confira a partida e o certificado.' >&2; exit 1; }
jq -e --arg url "$authority" '.issuer==$url' /tmp/discovery >/dev/null
curl -fsS --cacert /exchange/issuer.crt --max-time 10 \
    -d grant_type=client_credentials -d client_id=relatorio \
    --data-urlencode client_secret@/exchange/service \
    "$authority/protocol/openid-connect/token" |
    jq -er '"Authorization: Bearer " + .access_token' > /tmp/bearer

call() {
    local path=$1 expected=$2 code
    shift 2
    code=$(curl -sS --cacert /exchange/api.crt --max-time 15 \
        -H @/tmp/bearer -o /tmp/body -w '%{http_code}' \
        "https://api:8443/api/documentos$path" "$@")
    echo "Relatório $path recebeu $code"
    test "$code" = "$expected"
}
call "" 200
jq -e '.==[{"id":1,"title":"Ata da escola"}]' /tmp/body >/dev/null
call /2 404
call /1/titulo 403 --json '{"title":"Indevido"}'
call /1 200
jq -e '.title=="Ata da escola"' /tmp/body >/dev/null
echo 'OK — leitura limitada ao serviço e à organização'
