#!/usr/bin/env bash
# Iniciar pelo Bash na raiz do acervo. Nunca monte o perfil de estudo.
set -euo pipefail
cd "$(dirname "$0")"
provas=$PWD
cd ../../../..
base=$(mktemp -d)
trap 'rm -r -- "$base"' EXIT
git archive 256f067 books/csharp/reembolsos/project | tar -x -C "$base"
cd "$base/books/csharp/reembolsos/project"
export COMPOSE_PROJECT_NAME="parecer-reembolsos-$$-$RANDOM" COMPOSE_DISABLE_ENV_FILE=1
lab() { docker compose -f compose.yaml "$@"; }
trap 'lab down --volumes --rmi local; rm -r -- "$base"' EXIT
lab run --rm --build --no-deps -T -v "$PWD:/work:ro" -v "$provas:/provas:ro" \
    -e DOTNET_PROCESSOR_COUNT=3 -e DOTNET_CLI_UI_LANGUAGE=en dev bash /provas/contraprovas.sh
