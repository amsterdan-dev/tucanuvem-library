#!/usr/bin/env bash
set -euo pipefail
if [[ $# != 2 ]]; then
    printf 'Uso: %s contrato-base contrato-novo\n' "$0" >&2
    exit 2
fi
base=$(realpath "$1")
revision=$(realpath "$2")
test -f "$base" && test -f "$revision"
exec docker run --rm --network none \
    --mount "type=bind,source=$base,target=/base.json,readonly" \
    --mount "type=bind,source=$revision,target=/revision.json,readonly" \
    tufin/oasdiff:v1.45.0 breaking --fail-on ERR /base.json /revision.json
