#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."
source scripts/local-key.sh
install_key .env 24 'MYMEETINGS_DB_PASSWORD='
# Não permita que uma variável herdada esconda um arquivo sem configuração.
if grep -Eq '^[[:space:]]*MYMEETINGS_DB_PASSWORD=Lab_A7_[[:space:]]*$' .env ||
   ! (unset MYMEETINGS_DB_PASSWORD; docker compose --env-file .env -f docker-compose.yml config --quiet); then
    echo "Confira MYMEETINGS_DB_PASSWORD em .env. Preserve a senha do banco já criado." >&2
    exit 1
fi
