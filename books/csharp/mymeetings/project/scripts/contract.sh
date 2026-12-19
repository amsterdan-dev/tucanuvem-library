#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."
backend=$(docker compose ps -q backend)
[[ -n $backend ]] || { echo "Inicie o backend e aguarde /health/ready." >&2; exit 1; }
# O gerador trabalha em cópia temporária. Só os dois resultados voltam ao projeto.
docker run --rm --network "container:$backend" --user "$(id -u):$(id -g)" \
    -e HOME=/tmp -e MYMEETINGS_OPENAPI_URL=http://127.0.0.1:5000/swagger/v1/swagger.json \
    -v "$PWD:/source:ro" -v "$PWD/contracts:/contracts" -v "$PWD/apps/web/src/api:/client" \
    node:24-bookworm-slim bash -ec '
        work=$(mktemp -d)
        cd "$work"
        tar -C /source --exclude=node_modules --exclude=.output --exclude=.tanstack \
            -cf - apps/web package.json package-lock.json scripts/export-contract.mjs contracts | tar -xf -
        npm ci --no-fund
        npm run export:contract
        npm run generate:client
        npm run build
        npm run check
        cp contracts/mymeetings.openapi.json /contracts/
        cp apps/web/src/api/generated.ts /client/
    '
