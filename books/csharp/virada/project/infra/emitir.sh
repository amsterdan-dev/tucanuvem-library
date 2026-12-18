#!/usr/bin/env sh
set -eu
umask 077
cd /tmp
openssl req -x509 -newkey ec -pkeyopt ec_paramgen_curve:P-256 -nodes \
    -keyout raiz.key -out raiz.crt -days 30 -subj /CN=Oficina-Laboratorio \
    -addext basicConstraints=critical,CA:TRUE -addext keyUsage=critical,keyCertSign
openssl req -newkey ec -pkeyopt ec_paramgen_curve:P-256 -nodes \
    -keyout porta.key -out porta.csr -subj /CN=oficina.test
printf '%s\n' 'subjectAltName=DNS:oficina.test' 'extendedKeyUsage=serverAuth' \
    'basicConstraints=critical,CA:FALSE' > extensoes
openssl x509 -req -in porta.csr -CA raiz.crt -CAkey raiz.key -CAcreateserial \
    -out porta.crt -days 7 -extfile extensoes
openssl verify -CAfile raiz.crt -verify_hostname oficina.test porta.crt
cp porta.key porta.crt /certificados/
cp raiz.crt /publica/
chmod 644 /publica/raiz.crt
