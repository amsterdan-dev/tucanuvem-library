#!/usr/bin/env bash
# Exercita só a preparação em diretório novo. Não cria banco nem toca no .env do projeto.
set -euo pipefail
cd "$(dirname "$0")/.."
tmp=$(mktemp -d)
trap 'rm -rf -- "$tmp"' EXIT
mkdir "$tmp/scripts" "$tmp/bin"
cp compose.yaml "$tmp/"
cp scripts/{setup-local,local-key}.sh "$tmp/scripts"
cd "$tmp"
unset POSTGRES_PASSWORD COMPOSE_DISABLE_ENV_FILE COMPOSE_FILE
for tool in bash dirname docker; do ln -s "$(command -v "$tool")" "bin/$tool"; done
prepare() { PATH="$PWD/bin" bash scripts/setup-local.sh --prepare; }
if DOCKER_HOST=unix:///tmp/tucanuvem-sem-daemon.sock prepare 2>/dev/null; then exit 1; fi
test ! -e .env
prepare
grep -Eq '^POSTGRES_PASSWORD=[a-f0-9]{48}$' .env
cp .env inicial
prepare
cmp -s inicial .env
printf 'POSTGRES_PASSWORD=\n' > .env
cp .env vazio
if prepare 2>erro; then exit 1; fi
grep -q 'POSTGRES_PASSWORD' erro
cmp -s vazio .env
echo 'Gerador indisponível, criação sem OpenSSL local, repetição e recusa de valor vazio conferidos.'
