#!/usr/bin/env bash
# Executa uma reconstrução isolada. Nenhum comando livre do Markdown vira script.
set -euo pipefail
source "$(dirname "$0")/laboratorio.sh"
iniciar_laboratorio "$@"
cd "$(dirname "$0")/.."
[[ $# == 1 && $1 =~ ^[a-z0-9]+(-[a-z0-9]+)*$ ]] || exit 2
book=$1
category=csharp
if [[ -d books/architecture/$book/project ]]; then
    [[ ! -d books/csharp/$book/project ]] || { echo "Projeto ambíguo: $book" >&2; exit 1; }
    category=architecture
fi
case "$category/$book" in
    csharp/eshop-on-web|csharp/mymeetings) exec bash .github/casos/verificar.sh "$book" ;;
esac
cd "books/$category/$book/project"
export COMPOSE_PROJECT_NAME="${TUCANUVEM_LAB_ID:-tucanuvem-$book-$$-$RANDOM}"
export COMPOSE_DISABLE_ENV_FILE=1
chave() { docker run --rm "${marcadores[@]}" --network none mcr.microsoft.com/dotnet/sdk:10.0.405 cat /proc/sys/kernel/random/uuid; }
arquivo=compose.yaml
servicos=()
case "$category/$book" in
    csharp/cofre) servicos=(db s3) ;;
    csharp/circula|csharp/pauta) arquivo=compose.editorial.yaml ;;
    csharp/almoxarifado)
        ALMOX_PASSWORD=$(chave)
        export ALMOX_PASSWORD
        servicos=(db) ;;
    csharp/avisos)
        FILA_CHAVE=$(chave)
        export FILA_CHAVE
        servicos=(broker) ;;
    csharp/vitrine)
        BANCO_CHAVE=$(chave)
        REDIS_CHAVE=$(chave)
        export BANCO_CHAVE REDIS_CHAVE
        servicos=(db redis) ;;
    csharp/ingressos)
        BANCO_CHAVE=$(chave)
        ADMIN_CHAVE=$(chave)
        export BANCO_CHAVE ADMIN_CHAVE
        servicos=(db) ;;
    *)
        if [[ -f compose.editorial.yaml ]]; then arquivo=compose.editorial.yaml; fi ;;
esac
if [[ $arquivo == compose.yaml && ! -f scripts/validar.sh ]]; then
    echo "Falta a receita editorial de $book. Consulte docs/validacao.md." >&2
    exit 1
fi
lab() { compor_laboratorio -f "$arquivo" "$@"; }
trap 'lab down --volumes --rmi local' EXIT
if [[ $arquivo == compose.editorial.yaml ]]; then
    lab run --build --rm -T livro
    case "$category/$book" in
        architecture/grade-onze) bash scripts/provar-banco.sh; exit 0 ;;
        csharp/circula) teste=compose.test.yaml ;;
        csharp/pauta)
            PAUTA_PG_PASSWORD=$(chave)
            export PAUTA_PG_PASSWORD
            teste=compose.pg.yaml ;;
        *) exit 0 ;;
    esac
    lab down --volumes --rmi local
    arquivo=$teste
    lab up --build --abort-on-container-exit --exit-code-from testes
    exit 0
fi
if (( ${#servicos[@]} )); then lab up -d --wait "${servicos[@]}"; fi
if [[ $category/$book == csharp/ingressos ]]; then
    for nome in ingressos provas; do
        lab exec -T db psql -v ON_ERROR_STOP=1 -U aluno -d "$nome" <db/leitura.sql
    done
fi
lab run --rm --build --no-deps -T -e DOTNET_PROCESSOR_COUNT=2 -v .:/work:ro -v ../pt-br:/pt-br:ro dev bash scripts/validar.sh
