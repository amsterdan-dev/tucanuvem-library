#!/usr/bin/env bash
set -euo pipefail
export npm_config_fund=false npm_config_audit=false
mkdir /tmp/encontros
cd /tmp/encontros
for etapa in /etapas/[0-9][0-9]; do
    n=${etapa##*/}
    cp -R "$etapa/." .
    bash -n m
    for script in scripts/*.sh; do bash -n "$script"; done
    if [[ $n < 19 ]]; then continue; fi
    # Aplique as mudanças na árvore do aluno, sem produtos do Vite ou do Orval anterior.
    if [[ $n != 19 && ! -d $etapa/apps/web && ! -d $etapa/contracts ]]; then continue; fi
    echo "Cliente do Encontros · capítulo $n"
    (
        cd apps/web
        if [[ $n == 19 || -f $etapa/apps/web/package-lock.json ]]; then npm ci; fi
        cp src/api/generated.ts /tmp/versionado.ts
        npm run generate:client
        cmp /tmp/versionado.ts src/api/generated.ts
        npm run build
        npm run check
    )
done
