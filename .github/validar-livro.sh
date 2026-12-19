#!/usr/bin/env bash
# Executa uma reconstrução isolada. Nenhum comando livre do Markdown vira script.
set -euo pipefail
cd "$(dirname "$0")/.."
[[ $# == 1 && $1 =~ ^[a-z0-9]+(-[a-z0-9]+)*$ ]] || exit 2
book=$1
case "$book" in
    eshop-on-web|mymeetings) exec bash .github/casos/verificar.sh "$book" ;;
esac
cd "books/csharp/$book/project"
export COMPOSE_PROJECT_NAME="margem-$book-$$-$RANDOM"
export COMPOSE_DISABLE_ENV_FILE=1
chave() { docker run --rm --network none mcr.microsoft.com/dotnet/sdk:10.0.405 cat /proc/sys/kernel/random/uuid; }
arquivo=compose.yaml
servicos=()
case "$book" in
    cofre) servicos=(db s3) ;;
    circula|pauta) arquivo=compose.editorial.yaml ;;
    almoxarifado)
        ALMOX_PASSWORD=$(chave)
        export ALMOX_PASSWORD
        servicos=(db) ;;
    avisos)
        FILA_CHAVE=$(chave)
        export FILA_CHAVE
        servicos=(broker) ;;
    vitrine)
        BANCO_CHAVE=$(chave)
        REDIS_CHAVE=$(chave)
        export BANCO_CHAVE REDIS_CHAVE
        servicos=(db redis) ;;
    ingressos)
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
lab() { docker compose -f "$arquivo" "$@"; }
trap 'lab down --volumes --rmi local' EXIT
if [[ $arquivo == compose.editorial.yaml ]]; then
    lab run --build --rm -T livro
    case "$book" in
        circula) teste=compose.test.yaml ;;
        pauta)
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
if [[ $book == ingressos ]]; then
    for nome in ingressos provas; do
        lab exec -T db psql -v ON_ERROR_STOP=1 -U aluno -d "$nome" <db/leitura.sql
    done
fi
lab run --rm --build --no-deps -T -e DOTNET_PROCESSOR_COUNT=2 -v .:/work:ro -v ../pt-br:/pt-br:ro dev bash scripts/validar.sh
