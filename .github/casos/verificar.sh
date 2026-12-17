#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/../.."
case "$1" in mymeetings|eshop-on-web) book=$1 ;; *) exit 2 ;; esac
project="$PWD/books/csharp/$book"
scripts="$PWD/.github/casos"
steps=$(mktemp -d)
trap 'rm -rf -- "$steps"' EXIT
docker run --rm --network none --user "$(id -u):$(id -g)" \
    -v "$scripts:/scripts:ro" -v "$project/pt-br:/livro/pt-br:ro" -v "$steps:/etapas" \
    python:3.13-slim python /scripts/reconstruir.py "$@"
if [[ ${2:-} == --registrar ]]; then exit 0; fi
chmod 755 "$steps"
export COMPOSE_PROJECT_NAME="aulas-$book-$$-$RANDOM" COMPOSE_DISABLE_ENV_FILE=1
LAB_DB_KEY=$(docker run --rm --network none mcr.microsoft.com/dotnet/sdk:10.0.405 cat /proc/sys/kernel/random/uuid)
export LAB_DB_KEY
lab() { docker compose -f "$project/project/compose.provas.yaml" "$@"; }
trap 'lab down --volumes; rm -rf -- "$steps"' EXIT
lab up -d --wait db
lab run --rm --no-deps -T -v "$steps:/etapas:ro" -v "$scripts:/scripts:ro" \
    --entrypoint bash tests /scripts/compilar.sh "$book"
