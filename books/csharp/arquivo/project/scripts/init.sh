#!/usr/bin/env bash
set -euo pipefail
umask 077
openssl req -x509 -newkey rsa:2048 -nodes -days 1 -subj /CN=api \
    -addext 'subjectAltName=DNS:api' \
    -keyout /private/api.key -out /private/api.crt 2>/dev/null
cp /private/api.crt /exchange/
{ openssl rand -hex 32; } | tr -d '\n' > /exchange/login
printf 'Az3!' >> /exchange/login
chmod 700 /private /exchange
chown -R 1654:1654 /private /exchange
