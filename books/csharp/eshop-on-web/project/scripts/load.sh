#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."
export COMPOSE_PROJECT_NAME="carga-balcao-$$-$RANDOM" COMPOSE_DISABLE_ENV_FILE=1
source scripts/local-key.sh
POSTGRES_PASSWORD=$(new_key)
export POSTGRES_PASSWORD
lab() { docker compose -f compose.yaml -f compose.provas-web.yaml -f compose.load.yaml "$@"; }
trap 'lab down --volumes --rmi local' EXIT
lab up -d --build --wait --wait-timeout 240 storefront
lab run --rm -T --no-deps k6
