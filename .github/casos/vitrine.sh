#!/usr/bin/env bash
set -euo pipefail
export npm_config_fund=false npm_config_audit=false
mkdir /tmp/loja
cd /tmp/loja
for pasta in /provas/[0-9][0-9]; do
    n=$(basename "$pasta")
    echo "Vitrine $n"
    bash -n "$pasta/m"
    for script in "$pasta"/scripts/*.sh; do bash -n "$script"; done
    # Não leve o cliente ou as rotas geradas de uma etapa à seguinte.
    if [[ $n == 06 ]]; then
        cp -R "$pasta/." .
        npm ci
    else
        cmp package.json "$pasta/package.json"
        cmp apps/storefront/package.json "$pasta/apps/storefront/package.json"
        rm -rf apps/storefront/src
        cp -R "$pasta/." .
    fi
    npm run generate:client
    if [[ $n == 06 ]]; then
        teste=apps/storefront/src/api/catalog-probe.ts
        cp .prova/catalog-probe.ts "$teste"
        npm run check
        sed -i "s/page: 1/page: '1'/" "$teste"
        if npm run check >/tmp/erro 2>&1; then
            echo "O cliente aceitou uma página em texto" >&2
            exit 1
        fi
        grep -E 'catalog-probe\.ts.*TS2322' /tmp/erro
        cp .prova/catalog-probe.ts "$teste"
        npm run check
        rm "$teste"
    else
        npm run build >/tmp/build.log || { tail -40 /tmp/build.log; exit 1; }
        npm run check
    fi
    cp package-lock.json "$pasta/"
    cp apps/storefront/src/api/generated.ts "$pasta/apps/storefront/src/api/"
done
