#!/usr/bin/env bash
set -euo pipefail
base=http://api:8080
curl -fsS --retry 12 --retry-delay 1 --retry-connrefused --max-time 5 "$base/pronto" |
    jq -e '.service == "tarifa"'

quote() {
    curl -fsS --max-time 5 -H "Content-Type: application/json" \
        -d "{\"entry\":\"$1\",\"voucher\":true}" "$base/saidas"
}

quote "$(date -u -d '1 minute ago' +%FT%TZ)" |
    jq -e '.cents == 0 and .line == "L|ISENTO "'
quote "$(date -u -d '36 hours ago' +%FT%TZ)" |
    jq -e '.cents as $c | ([2800,3400,3650,3900,4150,4400] | index($c)) != null
           and (.line | startswith("P|"))'

code=$(curl -sS --max-time 5 -H "Content-Type: application/json" \
    -o /tmp/problem -w '%{http_code}' -d '{}' "$base/saidas")
test "$code" = 400
jq -e '.status == 400' /tmp/problem
echo "Imagem verificada pela rede."
