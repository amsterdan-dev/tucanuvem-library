#!/usr/bin/env bash
set -euo pipefail
dc() { docker compose -p "arquivo-id-$$" -f compose.lab.yaml -f compose.id.yaml "$@"; }
trap 'dc down --volumes --rmi local' EXIT
dc build init api client browser
dc run --rm -T init
dc up -d issuer api
dc run --rm -T client bash /proof/service.sh
dc run --rm -T browser
