#!/usr/bin/env bash
# Máquina A, em um processo Bash próprio.
set -euo pipefail
docker build -t sonda-traco:2.11.9 - <<'IMAGEM'
FROM caddy:2.11.9-alpine
RUN apk add --no-cache openssl curl
ENV XDG_DATA_HOME=/tmp/dados XDG_CONFIG_HOME=/tmp/config HOME=/tmp
USER 1000:1000
IMAGEM
docker run --rm --network none -i --entrypoint sh sonda-traco:2.11.9 -es <<'DOCKER'
umask 077
cd /tmp
openssl req -x509 -newkey rsa:2048 -nodes -days 1 -subj /CN=127.0.0.1 \
  -addext 'subjectAltName=IP:127.0.0.1' -keyout folha.key -out folha.crt \
  2>emissao || { cat emissao >&2; exit 1; }
export SSL_CERT_FILE=/tmp/folha.crt
cat > Caddyfile <<'CADDY'
{
    admin off
    auto_https off
    servers {
        protocols h1 h2 h3
    }
}
https://127.0.0.1:9443 {
    bind 127.0.0.1
    tls /tmp/folha.crt /tmp/folha.key
    respond "origem {http.request.proto} {http.request.method} {http.request.uri} 42"
}
http://127.0.0.1:9080 {
    bind 127.0.0.1
    reverse_proxy https://127.0.0.1:9443 {
        transport http {
            versions 3
        }
    }
}
CADDY
caddy run --config /tmp/Caddyfile >log 2>&1 &
pid=$!
trap 'kill "$pid" 2>/dev/null || true' EXIT
curl --noproxy '*' --retry-connrefused --retry 4 --max-time 6 -fsSi \
  http://127.0.0.1:9080/etiqueta >resposta 2>cliente || {
    cat cliente log >&2
    exit 1
  }
grep -E '^(HTTP/|Via:|origem )' resposta
printf '\n'
grep -Fq 'HTTP/1.1 200 OK' resposta
grep -q '^origem HTTP/3[.]0 GET /etiqueta 42' resposta
DOCKER
