#!/usr/bin/env bash
set -euo pipefail
cd /work
dir=$(mktemp -d)
tar tzf /pt-br/arquivos/cofre.tar.gz | LC_ALL=C sort > "$dir/nomes"
printf "cofre/%s\n" LICENSE-CODE.txt .dockerignore Dockerfile Cofre.csproj packages.lock.json compose.yaml m montar validar s3/Dockerfile aulas/??/*.cs aulas/??/defeito | LC_ALL=C sort > "$dir/esperados"
diff "$dir/esperados" "$dir/nomes"
tar xzf /pt-br/arquivos/cofre.tar.gz -C "$dir"
for item in LICENSE-CODE.txt .dockerignore Dockerfile Cofre.csproj packages.lock.json compose.yaml m montar validar s3 aulas; do
    diff -r "$item" "$dir/cofre/$item"
done
cd "$dir/cofre"
test -x m
bash validar

bash /work/scripts/oficinas.sh
