#!/usr/bin/env bash
set -euo pipefail
bash /proof/init.sh
umask 077
openssl req -x509 -newkey rsa:2048 -nodes -days 1 -subj /CN=issuer \
    -addext 'subjectAltName=DNS:issuer' \
    -keyout /authority/issuer.key -out /authority/issuer.crt 2>/dev/null
cp /authority/issuer.crt /private/
cp /authority/issuer.crt /exchange/
cp /authority/issuer.crt /desk/
cat /exchange/api.crt /exchange/issuer.crt > /desk/trust.pem
chmod 700 /desk
python3 /proof/realm.py
chown -R 1000:0 /authority
chmod 700 /authority
chown -R 1654:1654 /private /exchange /desk
