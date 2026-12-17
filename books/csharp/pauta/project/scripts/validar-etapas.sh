#!/usr/bin/env bash
set -euo pipefail
cd /work
work=$(mktemp -d)
trap 'rm -r -- "$work"' EXIT
for stage in 01 02 03 04 05 06 07 08 09 10 11 12 13 14 15 16; do
    dir="$work/$stage"
    python3 scripts/etapas.py "$stage" "$dir"
    (
        cd "$dir"
        test -x m
        sh -n m
        for file in scripts/*.sh; do
            if [[ -f $file ]]; then bash -n "$file"; fi
        done
        case "$stage" in
            01|02|03) bash /work/scripts/primeiras-etapas.sh "$stage" ;;
            04|05|06|07|08|09) bash /work/scripts/recursos.sh "$stage" ;;
            *) bash scripts/contrato.sh ;;
        esac
        if [[ $stage == 09 ]]; then
            dotnet run --file laboratorio/Filtro.cs > "$dir/result"
            grep -F '2 HTTP 200 filtro=1' "$dir/result"
            grep -F 'abc HTTP 400 filtro=1' "$dir/result"
        fi
    )
    echo "Etapa $stage validada."
done
echo '16 etapas compiladas e testadas. Execute também a prova em PostgreSQL.'
