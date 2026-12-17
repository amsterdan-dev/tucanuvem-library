#!/usr/bin/env bash
set -euo pipefail
tmp=$(mktemp -d)
trap 'rm -r -- "$tmp"' EXIT
mkdir -p "$tmp/src/Estoque"
cp -R global.json .config "$tmp"
cp -R src/Estoque/{*.cs,*.csproj,Migrations} "$tmp/src/Estoque"
cd "$tmp"
dotnet tool restore
dotnet build src/Estoque -warnaserror
dotnet ef migrations has-pending-model-changes --project src/Estoque --no-build
dotnet ef database update --project src/Estoque --no-build
dotnet run --project src/Estoque --no-build --no-launch-profile -- --Experimento=disputa
dotnet run --project src/Estoque --no-build --no-launch-profile -- --Experimento=consultas
dotnet run --project src/Estoque --no-build --no-launch-profile -- --Experimento=relacoes
dotnet run --project src/Estoque --no-build --no-launch-profile -- --Experimento=isolamento
dotnet run --project src/Estoque --no-build --no-launch-profile -- --Experimento=preencher
