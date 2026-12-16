#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."

port="${SHOP_CONTRACT_PORT:-5211}"
temp_dir="$(mktemp -d)"
export ASPNETCORE_ENVIRONMENT=Testing ConnectionStrings__Shop='Host=127.0.0.1;Database=eshop_contract'
dotnet src/Shop.Api/bin/Release/net10.0/Shop.Api.dll --urls "http://127.0.0.1:$port" > "$temp_dir/api.log" 2>&1 &
pid=$!
cleanup() {
    kill "$pid" 2>/dev/null || true
    wait "$pid" 2>/dev/null || true
    rm -r "$temp_dir"
}
trap cleanup EXIT
for ((attempt = 0; attempt < 40; attempt++)); do
    if curl --fail --silent "http://127.0.0.1:$port/openapi/v1.json" > "$temp_dir/openapi.json"; then
        mv "$temp_dir/openapi.json" contracts/openapi.json
        npm run generate:client
        exit
    fi
    if ! kill -0 "$pid" 2>/dev/null; then break; fi
    sleep 1
done
cat "$temp_dir/api.log" >&2
exit 1
