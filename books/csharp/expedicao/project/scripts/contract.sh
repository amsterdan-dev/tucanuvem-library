#!/usr/bin/env bash
set -euo pipefail
work=$(mktemp -d)
cleanup() {
    if [[ -n ${pid:-} ]]; then kill "$pid" || :; wait "$pid" || :; fi
    rm -r -- "$work"
}
trap cleanup EXIT
dotnet build src/Shipping -warnaserror
touch "$work/log"
ASPNETCORE_ENVIRONMENT=Development dotnet src/Shipping/bin/Debug/net10.0/Shipping.dll \
    --urls http://127.0.0.1:0 >"$work/log" 2>&1 &
pid=$!
for i in {1..150}; do
    url=$(sed -n 's/.*Now listening on: \(http:\/\/127\.0\.0\.1:[0-9]*\).*/\1/p' "$work/log")
    if [[ -n $url ]]; then break; fi
    sleep 0.1
done
test -n "$url" || { cat "$work/log"; exit 1; }
curl -fsS "$url/openapi/v1.json" >"$work/spec"
jq -S '{
  result: .paths["/etiquetas"].post.responses["200"].content["application/json"].schema."$ref",
  fields: (.components.schemas.Label.properties | map_values(.type))
}' "$work/spec" >"$work/now"
diff -u labs/Contract/approved.json "$work/now"
PACT_DO_NOT_TRACK=true dotnet run --project labs/Contract -- "$url" "$work"
