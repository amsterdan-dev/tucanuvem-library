#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."

files=(-f compose.yaml)
mode=(-d)
for option in "$@"; do
    case "$option" in
        --watch) files+=(-f compose.dev.yaml); mode=(--watch) ;;
        --observe) files+=(-f compose.observability.yaml) ;;
        *) printf 'Uso: %s [--watch] [--observe]\n' "$0" >&2; exit 2 ;;
    esac
done

if [[ ! -f .env ]]; then
    umask 077
    (set -o noclobber; printf 'POSTGRES_PASSWORD=%s\n' "$(openssl rand -hex 24)" > .env)
fi
exec docker compose "${files[@]}" up --build "${mode[@]}"
