#!/bin/sh
set -eu
cd /dados
umask 077
for nome in banco migrador mesa Clara Davi Nara Bia; do
  if [ ! -e "$nome" ]; then
    printf 'Aa9!%s\n' "$(openssl rand -hex 24)" > "$nome"
  fi
done
if [ ! -e local.crt ] && [ ! -e local.key ]; then
  openssl req -x509 -newkey rsa:3072 -nodes -days 30 \
    -subj /CN=localhost -addext subjectAltName=DNS:localhost \
    -keyout local.key -out local.crt 2>/dev/null
fi
chmod 444 banco migrador mesa Clara Davi Nara Bia local.crt local.key
