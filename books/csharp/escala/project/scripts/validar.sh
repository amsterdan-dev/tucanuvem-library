#!/usr/bin/env bash
# Executado dentro do SDK. Os blocos de terminal da aula nunca viram comandos.
set -euo pipefail
ulimit -c 0
if [[ -f /chaves/papel ]]; then
    ESCALA_CHAVE=$(cat /chaves/papel)
    export ESCALA_CHAVE
fi
export NUGET_PACKAGES=/tmp/nuget
raiz=$(mktemp -d)
cp /work/scripts/Prova.cs /work/scripts/Prova.csproj "$raiz/"
cd "$raiz"
dotnet build Prova.csproj -c Release -warnaserror
if [[ $# == 1 && $1 == --todas ]]; then
    for numero in {01..15}; do
        dotnet bin/Release/net10.0/Prova.dll "$numero"
    done
else
    dotnet bin/Release/net10.0/Prova.dll "$@"
fi
