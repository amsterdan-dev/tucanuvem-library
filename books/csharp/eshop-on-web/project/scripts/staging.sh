#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."
source scripts/local-key.sh

compose=(docker compose -p "${STAGING_PROJECT_NAME:-eshop-staging}" -f compose.staging.yaml)
case "${1:-}" in
  deploy)
    install -d -m 700 .local/staging
    umask 077
    for secret in schema-password runtime-password; do
      path=".local/staging/$secret"
      if [[ ! -e "$path" && ! -L "$path" ]]; then
        password=$(new_key)
        (set -o noclobber; printf '%s\n' "$password" > "$path")
        unset password
      fi
      if [[ ! -f "$path" || -L "$path" ]] || ! grep -q '[^[:space:]]' "$path"; then
        echo "Verifique $path. Restaure o valor original se já houver um banco." >&2
        exit 2
      fi
    done
    smtp=.local/staging/smtp-password
    if [[ -n "${STAGING_SMTP_USER:-}" && ! -s "$smtp" ]]; then
      printf 'Configure %s com a senha SMTP antes de executar o deploy.\n' "$smtp" >&2
      exit 2
    fi
    [[ ! -L "$smtp" ]] || exit 2
    if [[ ! -e "$smtp" ]]; then (set -o noclobber; : > "$smtp"); fi
    # O diretório privado restringe o acesso no host. O processo do serviço lê o arquivo montado.
    chmod 444 .local/staging/{schema-password,runtime-password,smtp-password}
    "${compose[@]}" up -d --wait database
    "${compose[@]}" build api storefront
    "${compose[@]}" run --rm -T --no-deps migrate
    "${compose[@]}" up -d api storefront gateway
    if [[ "${STAGING_SMTP_HOST:-smtp}" == smtp ]]; then
      "${compose[@]}" up -d smtp
    fi
    ;;
  smoke)
    gateway=$("${compose[@]}" ps -q gateway)
    [[ -n $gateway ]] || { echo 'Inicie a homologação antes da prova.' >&2; exit 2; }
    cert=$(mktemp)
    trap 'rm -f "$cert"' EXIT
    for ((attempt=0; attempt<30; attempt++)); do
      if "${compose[@]}" cp gateway:/data/caddy/pki/authorities/local/root.crt "$cert" >/dev/null 2>&1; then
        docker run --rm --network "container:$gateway" --user "$(id -u):$(id -g)" \
          -v "$cert:/tmp/root.crt:ro" -v "$PWD/scripts/smoke.sh:/smoke.sh:ro" \
          mcr.microsoft.com/dotnet/sdk:10.0.405 bash /smoke.sh "${STAGING_HOST:-localhost}" "${STAGING_HTTPS_PORT:-5443}"
        exit
      fi
      sleep 1
    done
    echo 'A autoridade local do Caddy não ficou disponível.' >&2
    exit 1
    ;;
  down) "${compose[@]}" --profile mail-capture down ;;
  *) printf 'Uso: %s deploy|smoke|down\n' "$0" >&2; exit 2 ;;
esac
