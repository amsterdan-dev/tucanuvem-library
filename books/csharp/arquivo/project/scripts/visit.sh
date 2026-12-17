#!/usr/bin/env bash
set -euo pipefail
node=${1:?Servidor}
expected=${2:?Status esperado}
url=https://api:8443
request() {
    curl -sS --max-time 5 --cacert /exchange/api.crt \
        --connect-to "api:8443:$node:8443" "$@"
}
request --fail --retry 25 --retry-all-errors --retry-delay 1 "$url/pronto" |
    jq -e '.service=="arquivo"' >/dev/null
jar=/exchange/session
if [[ $node == api ]]; then
    umask 077
    request --fail -c "$jar" "$url/csrf" |
        jq -er '"X-CSRF: " + .token' > /tmp/header
    status=$(jq -nc --rawfile password /exchange/login '{user:"ana",password:$password}' |
        request -H @/tmp/header -b "$jar" -c "$jar" --json @- \
            -o /dev/null -w '%{http_code}' "$url/conta/entrar")
    test "$status" = 204
fi
status=$(request -b "$jar" -o /tmp/body -w '%{http_code}' "$url/documentos/1")
echo "$node recebeu $status"
test "$status" = "$expected"
if [[ $status == 200 ]]; then
    jq -e '.id==1 and .title=="Ata da escola"' /tmp/body >/dev/null
else
    test ! -s /tmp/body
fi
