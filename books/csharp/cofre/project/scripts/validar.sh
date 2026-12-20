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
# Um recibo ambíguo passa pela política padrão. Altere só uma cópia do kit.
(
    cp -r . "$dir/permissivo"
    cd "$dir/permissivo"
    sed -i 's/AllowDuplicateProperties = false/AllowDuplicateProperties = true/' aulas/01/Base.cs
    rc=0
    DESTINO=$(mktemp -d) bash montar 04 aula > "$dir/duplo" 2>&1 || rc=$?
    if [[ $rc != 42 ]] || ! grep -Fxq 'regra texto duplo esperado 400 obtido 204' "$dir/duplo"; then
        cat "$dir/duplo"
        exit 1
    fi
    echo 'VERMELHO 04 · texto duplo'
)
bash validar

bash /work/scripts/oficinas.sh
