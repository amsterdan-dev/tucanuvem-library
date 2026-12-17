#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."
export COMPOSE_PROJECT_NAME="web-loja-$$-$RANDOM" COMPOSE_DISABLE_ENV_FILE=1
POSTGRES_PASSWORD=$(docker run --rm --network none mcr.microsoft.com/dotnet/sdk:10.0.405 cat /proc/sys/kernel/random/uuid)
export POSTGRES_PASSWORD
lab() { docker compose -f compose.yaml -f compose.provas-web.yaml "$@"; }
trap 'lab down --volumes --rmi local' EXIT
lab up -d --build --wait --wait-timeout 200 storefront
lab run --rm -T --no-deps browser
