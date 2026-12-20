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
quote "$(date -u -d '1 minute ago' +%FT%T-00:00)" |
    jq -e '.cents == 0 and .line == "L|ISENTO "'
quote "$(date -u -d '36 hours ago' +%FT%TZ)" |
    jq -e '{
        "2800":"P|028,00", "3400":"P|034,00", "3650":"P|036,50",
        "3900":"P|039,00", "4150":"P|041,50", "4400":"P|044,00"
    } as $receipt |
    (.cents | type) == "number" and (.line | type) == "string" and
    .line == $receipt[.cents | tostring]'

code=$(curl -sS --max-time 5 -H "Content-Type: application/json" \
    -o /tmp/problem -w '%{http_code}' -d '{}' "$base/saidas")
test "$code" = 400
jq -e '.status == 400' /tmp/problem
echo "Imagem verificada pela rede."
