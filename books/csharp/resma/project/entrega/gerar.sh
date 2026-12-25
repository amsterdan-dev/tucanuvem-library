#!/bin/sh
set -eu
cd /dados
umask 077
falhar() { echo "Preparação interrompida. Confira $1." >&2; exit 1; }
tmp=$(mktemp -d .preparar.XXXXXXXX)
trap 'rm -f "$tmp"/*; rmdir "$tmp"' EXIT
nomes="banco migrador mesa Clara Davi Nara Bia"
existentes=0
for nome in $nomes; do
  if [ -e "$nome" ]; then
    [ "$(wc -c < "$nome")" -eq 53 ] && grep -Eq '^Aa9![0-9a-f]{48}$' "$nome" || falhar "$nome"
    existentes=$((existentes+1))
  fi
done
if [ "$existentes" -eq 0 ]; then
  for nome in $nomes; do
    valor=$(openssl rand -hex 24) || falhar "a fonte aleatória"
    [ "${#valor}" -eq 48 ] || falhar "o tamanho"
    printf 'Aa9!%s\n' "$valor" > "$tmp/$nome"
    grep -Eq '^Aa9![0-9a-f]{48}$' "$tmp/$nome" || falhar "a geração"
  done
  for nome in $nomes; do mv "$tmp/$nome" "$nome"; done
elif [ "$existentes" -ne 7 ]; then
  falhar "o conjunto de senhas"
fi
if [ ! -e local.crt ] && [ ! -e local.key ]; then
  openssl req -x509 -newkey rsa:3072 -nodes -days 30 \
    -subj /CN=localhost -addext subjectAltName=DNS:localhost \
    -keyout "$tmp/local.key" -out "$tmp/local.crt" 2>/dev/null
  mv "$tmp/local.key" local.key
  mv "$tmp/local.crt" local.crt
fi
[ -s local.crt ] && [ -s local.key ] || falhar "o par TLS"
openssl x509 -in local.crt -noout -checkend 0 >/dev/null || falhar "a validade TLS"
openssl x509 -in local.crt -noout -pubkey > "$tmp/cert"
openssl pkey -in local.key -passin pass: -pubout > "$tmp/pub"
cmp -s "$tmp/cert" "$tmp/pub" || falhar "a correspondência TLS"
chmod 444 banco migrador mesa Clara Davi Nara Bia local.crt local.key
