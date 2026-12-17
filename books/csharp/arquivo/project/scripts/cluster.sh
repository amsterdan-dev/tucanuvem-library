#!/usr/bin/env bash
set -euo pipefail
dc() { docker compose -p "arquivo-cluster-$$" -f compose.lab.yaml "$@"; }
trap 'dc down --volumes --rmi local' EXIT
dc build init seed api replica solo client
dc run --rm -T init
dc run --rm -T seed
dc up -d api
dc run --rm -T client bash /proof/visit.sh api 200
dc up -d replica solo
dc run --rm -T client bash /proof/visit.sh replica 200
dc run --rm -T client bash /proof/visit.sh solo 401
echo 'OK — sessão reconhecida apenas com o mesmo conjunto de chaves'
