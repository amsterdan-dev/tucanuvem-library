#!/usr/bin/env bash
# Confira o documento de descoberta da edição em uma rede descartável.
set -euo pipefail
source "$(dirname "$0")/laboratorio.sh"
iniciar_laboratorio "$@"
cd "$(dirname "$0")/../books/csharp/circula/project"
export COMPOSE_PROJECT_NAME="${TUCANUVEM_LAB_ID:-circula-issuer-$$-$RANDOM}"
lab() { compor_laboratorio -f compose.yaml -f compose.oidc.yaml "$@"; }
trap 'lab down --volumes --rmi local' EXIT
lab build certificado
lab run --rm -T certificado >/dev/null
lab up -d issuer
lab run --rm -T --no-deps certificado bash -ec '
  set -o pipefail
  url=https://issuer:8443/realms/circula
  curl --retry 45 --retry-delay 2 --retry-all-errors --max-time 6 -fs --cacert /tls/issuer.crt \
    "$url/.well-known/openid-configuration" | jq -e --arg url "$url" \
      ".issuer == \$url and .jwks_uri == ( \$url + \"/protocol/openid-connect/certs\")"
'
