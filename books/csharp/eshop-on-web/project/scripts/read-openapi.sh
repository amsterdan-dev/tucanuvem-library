#!/usr/bin/env bash
# Executado pelo SDK em um contêiner descartável, sem publicar portas.
set -euo pipefail
dotnet restore Shop.slnx --locked-mode
dotnet build src/Shop.Api -c Release --no-restore
export ASPNETCORE_ENVIRONMENT=Testing ConnectionStrings__Shop='Host=127.0.0.1;Database=eshop_contract'
origin=http://127.0.0.1:5211
dotnet src/Shop.Api/bin/Release/net10.0/Shop.Api.dll --urls "$origin" >/tmp/api.log 2>&1 &
pid=$!
trap 'kill "$pid" 2>/dev/null || true; wait "$pid" 2>/dev/null || true' EXIT
for ((attempt=0; attempt<40; attempt++)); do
    if curl -fs "$origin/openapi/v1.json" -o /tmp/openapi.json; then
        test -s /tmp/openapi.json
        cp /tmp/openapi.json contracts/openapi.json
        exit
    fi
    kill -0 "$pid" 2>/dev/null || break
    sleep 1
done
echo 'Falha ao exportar /openapi/v1.json. Confira a inicialização da API em Testing.' >&2
exit 1
