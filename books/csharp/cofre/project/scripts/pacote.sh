#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."
mkdir -p ../pt-br/arquivos
docker run --rm --network none --user "$(id -u):$(id -g)" -v "$PWD:/livro:ro" -w /livro \
  mcr.microsoft.com/dotnet/sdk:10.0.405 bash -ec '
    tar --mtime=@0 --sort=name --owner=0 --group=0 --transform="s,^,cofre/," -czf - \
      LICENSE-CODE.txt .dockerignore Dockerfile Cofre.csproj packages.lock.json compose.yaml m montar validar \
      s3/Dockerfile aulas/??/*.cs aulas/??/defeito
  ' > ../pt-br/arquivos/cofre.tar.gz
