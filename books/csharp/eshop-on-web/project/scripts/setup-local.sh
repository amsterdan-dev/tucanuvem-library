#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."
source scripts/local-key.sh

files=(-f compose.yaml)
mode=(-d)
prepare=false
for option in "$@"; do
    case "$option" in
        --watch) files+=(-f compose.dev.yaml); mode=(--watch) ;;
        --observe) files+=(-f compose.observability.yaml) ;;
        --prepare) prepare=true ;;
        *) printf 'Uso: %s [--prepare] [--watch] [--observe]\n' "$0" >&2; exit 2 ;;
    esac
done

if [[ -v POSTGRES_PASSWORD ]]; then
    echo 'POSTGRES_PASSWORD já existe no terminal. Use um terminal exclusivo para a loja e execute unset POSTGRES_PASSWORD antes de tentar novamente.' >&2
    exit 1
fi
if [[ ! -e .env && ! -L .env ]]; then
    password=$(new_key)
    (umask 077; set -o noclobber; printf 'POSTGRES_PASSWORD=%s\n' "$password" > .env)
    unset password
fi
if [[ ! -f .env ]] || ! docker compose --env-file .env "${files[@]}" config -q 2>/dev/null; then
    echo 'Configuração inválida. Confira POSTGRES_PASSWORD em .env. Preserve o arquivo e recupere a senha original se o banco já existir.' >&2
    exit 1
fi
if $prepare; then exit 0; fi
exec docker compose --env-file .env "${files[@]}" up --build "${mode[@]}"
