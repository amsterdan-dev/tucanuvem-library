#!/usr/bin/env bash
set -euo pipefail
if [[ $# != 2 || ! -f $1 || ! -f $2 ]]; then
    printf 'Uso: %s contrato-base contrato-novo\n' "$0" >&2
    exit 2
fi
# O diretório de trabalho e os caminhos relativos são os de quem chamou.
base=$1
revision=$2
[[ $base = /* ]] || base=$PWD/$base
[[ $revision = /* ]] || revision=$PWD/$revision
exec docker run --rm --network none \
    -v "$base:/base.json:ro" -v "$revision:/revision.json:ro" \
    tufin/oasdiff:v1.45.0 breaking --fail-on ERR /base.json /revision.json
