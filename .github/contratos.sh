#!/usr/bin/env bash
# Só os dois fontes independentes entram no contêiner.
set -euo pipefail
cd "$(dirname "$0")/.."
for sdk in 10.0.405 11.0.101; do
  for k in mymeetings eshop-on-web; do
    if [[ -n ${TUCANUVEM_LIVROS:-} && $TUCANUVEM_LIVROS != *"\"csharp/$k\""* ]]; then continue; fi
    echo "$sdk · $k"
    docker run --rm --init --network none --user "$(id -u):$(id -g)" \
      --memory 600m --cpus=2 -e DOTNET_PROCESSOR_COUNT=2 \
      -e DOTNET_CLI_WORKLOAD_UPDATE_NOTIFY_DISABLE=true -e HOME=/tmp -e DOTNET_NOLOGO=1 \
      -v "$PWD/books/csharp/$k/project/docs/modernidade:/lab:ro" -w /lab \
      "mcr.microsoft.com/dotnet/sdk:$sdk" bash -ec '
        mkdir /tmp/app
        cp *.cs /tmp/app
        cd /tmp/app
        exec dotnet run --file *.cs'
  done
done
