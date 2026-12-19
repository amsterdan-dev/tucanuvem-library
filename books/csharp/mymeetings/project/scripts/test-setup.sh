#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."
lab=$(mktemp -d)
trap 'rm -rf -- "$lab"' EXIT
cp -R scripts docker-compose.yml m "$lab"
cd "$lab"
source scripts/local-key.sh
# Simule falha na geração da segunda chave depois de salvar a primeira.
install_key first 24
(
    random_hex() { return 1; }
    install_key first 24
    if install_key second 16; then exit 1; fi
    [[ ! -e second ]]
)
install_key second 16
[[ -s first && -s second ]]
./m setup
cp .env previous
./m setup
cmp previous .env
: > .env
if ./m setup; then exit 1; fi
[[ ! -s .env ]]
printf 'MYMEETINGS_DB_PASSWORD=\n' > .env
if ./m setup; then exit 1; fi
cmp <(printf 'MYMEETINGS_DB_PASSWORD=\n') .env
echo 'Preparação, falha, repetição e preservação conferidas.'
