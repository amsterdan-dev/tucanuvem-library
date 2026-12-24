#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."
log=$(mktemp)
trap 'rm -f "$log"' EXIT
testar() {
  local esperado=$1 codigo=0 nome imagem
  shift
  "$@" >"$log" 2>&1 || codigo=$?
  if [[ $codigo != "$esperado" ]]; then tail -25 "$log"; exit 1; fi
  if (( esperado == 13 )); then
    grep -Fx 'esperada=rc2 recebida=rc1' "$log"
    if grep -q '^APROVADA ' "$log"; then exit 1; fi
  else
    grep -Fx 'reservas=1' "$log"
    grep -E '^APROVADA virada-ci-[0-9a-f-]+:rc1 sha256:[0-9a-f]{64}$' "$log"
    read -r _ imagem id < <(grep '^APROVADA ' "$log")
    test "$(docker image inspect --format '{{.Id}}' "$imagem")" = "$id"
    docker image rm "$imagem"
  fi
  nome=$(grep -Eo 'virada-ci-[0-9a-f-]{36}' "$log" | head -1) || test -n "$nome"
  test -n "$nome"
  local volumes redes containers imagens
  volumes=$(docker volume ls -q --filter "label=com.docker.compose.project=$nome")
  redes=$(docker network ls -q --filter "label=com.docker.compose.project=$nome")
  containers=$(docker ps -aq --filter "label=com.docker.compose.project=$nome")
  imagens=$(docker image ls -q "$nome:rc1")
  test -z "$volumes$redes$containers$imagens"
  echo "CI $codigo e limpeza conferidos"
}
testar 13 bash ci rc1 rc2
testar 0 bash ci rc1 rc1
testar 13 ./m ci rc1 rc2
testar 0 ./m ci rc1 rc1
