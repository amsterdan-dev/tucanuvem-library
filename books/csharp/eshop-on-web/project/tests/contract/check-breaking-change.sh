#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/../.."

temporary=$(mktemp -d)
trap 'rm -rf "$temporary"' EXIT
base=contracts/openapi.json
scripts/check-contract.sh "$base" "$base"
jq 'del(.paths["/api/orders/{id}"])' "$base" > "$temporary/breaking.json"
if scripts/check-contract.sh "$base" "$temporary/breaking.json" > "$temporary/report" 2>&1; then
    printf 'O verificador aceitou a remoção de um endpoint de pedidos.\n' >&2
    exit 1
fi
cat "$temporary/report"
grep -F 'api-path-removed' "$temporary/report"
