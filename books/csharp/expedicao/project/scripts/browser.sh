#!/usr/bin/env bash
set -euo pipefail
dc() { docker compose -p "exp-browser-$$" -f compose.prova.yaml -f compose.browser.yaml "$@"; }
trap 'dc down --volumes --rmi local' EXIT
dc up -d --build api
dc run --rm --build -T client
dc run --rm --build -T browser
