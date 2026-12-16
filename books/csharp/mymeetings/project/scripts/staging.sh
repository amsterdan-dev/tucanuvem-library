#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."

state_dir="${MYMEETINGS_STAGING_STATE_DIR:-.local/staging}"
host="${MYMEETINGS_STAGING_HOST:-mymeetings.localhost}"
port="${MYMEETINGS_STAGING_HTTPS_PORT:-5444}"
origin="https://$host:$port"
image_prefix="${MYMEETINGS_STAGING_IMAGE_PREFIX:-mymeetings-staging}"
compose=(docker compose -f compose.staging.yaml)

usage() {
  printf 'Uso: %s build|deploy|rollback TAG, smoke|seed|down, backup|restore ARQUIVO\n' "$0" >&2
  exit 2
}

secrets() {
  umask 077
  mkdir -p -- "$state_dir"
  for secret in db-password encryption-key; do
    if [[ ! -s "$state_dir/$secret" ]]; then
      if [[ "$secret" == db-password ]]; then
        (set -o noclobber; openssl rand -hex 24 > "$state_dir/$secret")
      else
        (set -o noclobber; openssl rand -hex 16 > "$state_dir/$secret")
      fi
    fi
  done
  MYMEETINGS_STAGING_DB_PASSWORD="$(< "$state_dir/db-password")"
  MYMEETINGS_STAGING_ENCRYPTION_KEY="$(< "$state_dir/encryption-key")"
  export MYMEETINGS_STAGING_DB_PASSWORD MYMEETINGS_STAGING_ENCRYPTION_KEY
}

smoke() {
  local headers
  local request=(curl --cacert "$state_dir/root.crt" --resolve "$host:$port:127.0.0.1" --max-time 8 -fsS)
  for _ in $(seq 1 40); do
    if "${compose[@]}" cp gateway:/data/caddy/pki/authorities/local/root.crt "$state_dir/root.crt" >/dev/null 2>&1 &&
       "${request[@]}" "$origin/health/ready" >/dev/null 2>&1; then
      "${request[@]}" "$origin/" -o "$state_dir/smoke.html"
      grep -q 'MyMeetings' "$state_dir/smoke.html"
      headers=$("${request[@]}" -D - -o /dev/null "$origin/backend/api/userAccess/session/csrf")
      headers=${headers//$'\r'/}
      grep -Eqi '^strict-transport-security:' <<< "$headers"
      grep -Ei '^set-cookie: mymeetings\.csrf=' <<< "$headers" | grep -Eqi '; secure(;|$)'
      printf 'HTTPS, readiness, HTML do frontend e cookie CSRF seguro verificados em %s\n' "$origin"
      return
    fi
    sleep 2
  done
  "${compose[@]}" ps
  return 1
}

psql_in_staging() {
  "${compose[@]}" exec -T database sh -ec '
    exec psql -X -v ON_ERROR_STOP=1 -U "$POSTGRES_USER" -d "$POSTGRES_DB" "$@"
  ' psql "$@"
}

case "${1:-}" in
  build|deploy|rollback)
    [[ $# == 2 && "$2" =~ ^[a-zA-Z0-9_][a-zA-Z0-9_.-]{0,127}$ ]] || usage
    export MYMEETINGS_STAGING_RELEASE="$2"
    ;;
  backup|restore)
    [[ $# == 2 && -n "$2" ]] || usage
    ;;
  smoke|seed|down)
    [[ $# == 1 ]] || usage
    ;;
  *) usage ;;
esac

if [[ "$1" == build ]]; then
  for service in api web migrator; do
    if docker image inspect "$image_prefix-$service:$2" >/dev/null 2>&1; then
      printf 'A tag já existe em %s. Escolha outra versão.\n' "$image_prefix-$service:$2" >&2
      exit 1
    fi
  done
  docker build -t "$image_prefix-api:$2" src
  docker build -t "$image_prefix-web:$2" -f Dockerfile.web .
  docker build -t "$image_prefix-migrator:$2" -f src/Database/Dockerfile_DatabaseMigrator src
  exit
fi

secrets

case "$1" in
  deploy|rollback)
    for service in api web; do
      docker image inspect "$image_prefix-$service:$2" >/dev/null
    done
    if [[ "$1" == deploy ]]; then
      docker image inspect "$image_prefix-migrator:$2" >/dev/null
      "${compose[@]}" up -d --wait --wait-timeout 90 database mail
      "${compose[@]}" run --rm --no-deps --pull never migrator
    fi
    "${compose[@]}" up -d --no-deps --no-build --pull never backend web
    "${compose[@]}" up -d --no-deps gateway
    smoke
    ;;
  smoke) smoke ;;
  seed)
    psql_in_staging -f - < src/Database/CompanyName.MyMeetings.Database/Scripts/SeedDatabase.sql
    ;;
  backup)
    umask 077
    [[ ! -e "$2" && ! -L "$2" ]] || { printf 'O arquivo de backup já existe.\n' >&2; exit 1; }
    backup_tmp="$(mktemp -- "${2}.XXXXXX")"
    trap 'rm -f -- "$backup_tmp"' EXIT
    "${compose[@]}" exec -T database sh -ec '
      exec pg_dump --format=custom -U "$POSTGRES_USER" -d "$POSTGRES_DB"
    ' > "$backup_tmp"
    ln -- "$backup_tmp" "$2"
    ;;
  restore)
    [[ -s "$2" ]] || { printf 'Informe um arquivo de backup válido.\n' >&2; exit 1; }
    "${compose[@]}" up -d --wait --wait-timeout 90 database
    empty="$(psql_in_staging -At -c "SELECT count(*) FROM pg_namespace WHERE nspname NOT IN ('public', 'information_schema') AND nspname !~ '^pg_'")"
    [[ "$empty" == 0 ]] || { printf 'Use um projeto Compose com um banco vazio.\n' >&2; exit 1; }
    "${compose[@]}" exec -T database sh -ec '
      exec pg_restore --single-transaction --exit-on-error --no-owner --no-privileges         -U "$POSTGRES_USER" -d "$POSTGRES_DB"
    ' < "$2"
    ;;
  down) "${compose[@]}" down ;;
esac
