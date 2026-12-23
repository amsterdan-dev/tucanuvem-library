#!/usr/bin/env bash
set -euo pipefail
trial_id=$(docker run --rm --entrypoint cat mcr.microsoft.com/dotnet/sdk:10.0.405 /proc/sys/kernel/random/uuid)
project="exp-browser-${trial_id:?}"
echo "Ensaio $project" >&2
dc() { docker compose -p "$project" -f compose.prova.yaml -f compose.browser.yaml "$@"; }
trap 'dc down --volumes --rmi local' EXIT
dc up -d --build api
dc run --rm --build -T client
dc run --rm --build -T browser
