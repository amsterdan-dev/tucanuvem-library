#!/usr/bin/env bash
# Mesmo namespace de rede do Caddy. A URL mantém a origem pública para TLS e Host.
set -euo pipefail
origin="https://$1:$2"
request() {
    curl --cacert /tmp/root.crt --connect-to "$1:$2:127.0.0.1:8443" \
        --max-time 5 -fsS --retry 12 --retry-delay 1 --retry-all-errors "$origin$3" "${@:4}"
}
request "$1" "$2" /health/ready -o /dev/null
request "$1" "$2" / -o /tmp/loja.html
grep -q 'Catálogo' /tmp/loja.html
request "$1" "$2" /api/account/csrf -D /tmp/cabecalhos -o /dev/null
grep -Eiq '^set-cookie: shop[.]csrf=.*; secure;.*httponly' /tmp/cabecalhos
echo 'Caddy, HTTPS, prontidão, catálogo e cookie antifalsificação conferidos.'
