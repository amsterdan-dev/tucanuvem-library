#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."

compose=(docker compose -f compose.staging.yaml)
case "${1:-}" in
  deploy)
    install -d -m 700 .local/staging
    umask 077
    for secret in schema-password runtime-password; do
      path=".local/staging/$secret"
      if [[ ! -f "$path" ]]; then
        (set -o noclobber; openssl rand -hex 24 > "$path")
      fi
    done
    smtp=.local/staging/smtp-password
    if [[ ! -f "$smtp" ]]; then
      if [[ -n "${STAGING_SMTP_USER:-}" ]]; then
        printf 'Crie %s com a senha SMTP antes de executar o deploy.\n' "$smtp" >&2
        exit 2
      fi
      (set -o noclobber; : > "$smtp")
    fi
    # Compose mounts host files. The parent directory restricts access on the host.
    chmod 444 .local/staging/{schema-password,runtime-password,smtp-password}
    "${compose[@]}" up -d --wait database
    "${compose[@]}" build api storefront
    "${compose[@]}" run --rm --no-deps migrate
    "${compose[@]}" up -d api storefront gateway
    if [[ "${STAGING_SMTP_HOST:-smtp}" == smtp ]]; then
      "${compose[@]}" up -d smtp
    fi
    ;;
  smoke)
    origin="https://${STAGING_HOST:-localhost}:${STAGING_HTTPS_PORT:-5443}"
    cert=$(mktemp)
    trap 'rm -f "$cert"' EXIT
    for ((attempt=0; attempt<30; attempt++)); do
      if "${compose[@]}" cp gateway:/data/caddy/pki/authorities/local/root.crt "$cert" >/dev/null 2>&1 &&
        curl --cacert "$cert" --max-time 5 -fsS "$origin/health/ready" >/dev/null 2>&1; then
        curl --cacert "$cert" --max-time 10 -fsS "$origin/" -o .local/staging/smoke.html
        grep -q 'Catálogo' .local/staging/smoke.html
        headers=$(curl --cacert "$cert" --max-time 10 -fsS -D - -o /dev/null "$origin/api/account/csrf")
        grep -Eiq '^set-cookie: shop[.]csrf=.*; secure;.*httponly' <<< "$headers"
        printf 'HTTPS, API pronta, cookie antiforgery seguro e HTML SSR verificados em %s\n' "$origin"
        exit 0
      fi
      sleep 2
    done
    "${compose[@]}" ps
    exit 1
    ;;
  *) printf 'Uso: %s deploy|smoke\n' "$0" >&2; exit 2 ;;
esac
