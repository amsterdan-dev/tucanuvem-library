#!/usr/bin/env bash
set -euo pipefail
id=$(docker run --rm --network none --entrypoint cat mcr.microsoft.com/dotnet/sdk:10.0.405 /proc/sys/kernel/random/uuid)
project="arquivo-id-${id:?}"
echo "Ensaio $project"
dc() {
    local args=(-p "$project" -f compose.lab.yaml -f compose.id.yaml)
    if [[ -z ${ARQUIVO_REDE:-} ]]; then
        docker compose "${args[@]}" "$@"
        return
    fi
    [[ $ARQUIVO_REDE =~ ^10\.[0-9]{1,3}\.[0-9]{1,3}\.[0-9]{1,3}/2[4-8]$ ]] || {
        echo 'Confira ARQUIVO_REDE' >&2
        return 2
    }
    printf 'networks:\n  default:\n    ipam:\n      config:\n        - subnet: "%s"\n' "$ARQUIVO_REDE" |
        docker compose "${args[@]}" -f - "$@"
}
trap 'dc down --volumes --rmi local' EXIT
dc build init api client browser
dc run --rm -T init
dc up -d issuer api
dc run --rm -T client bash /proof/service.sh
dc run --rm -T browser
