#!/usr/bin/env bash
# Na CI, HEAD é o merge proposto do PR ou a ponta do push.
set -euo pipefail
base=${1:?Informe o SHA anterior, manual ou zeros}
head=${2:-HEAD}
all=${3:-false}
[[ $all == true || $all == false ]] || exit 2
git rev-parse --verify "$head^{commit}" >/dev/null
declare -A projects=() touched=()
out=$(mktemp)
trap 'rm -f -- "$out"' EXIT
git ls-tree -rd -z --name-only "$head" -- books/csharp/ books/architecture/ >"$out"
while IFS= read -r -d '' file; do
    if [[ $file =~ ^books/(csharp|architecture)/([^/]+)/project$ ]]; then
        category=${BASH_REMATCH[1]}
        book=${BASH_REMATCH[2]}
        [[ $book =~ ^[a-z0-9]+(-[a-z0-9]+)*$ ]] || { echo 'Identificador de projeto inválido' >&2; exit 1; }
        if [[ -n ${projects[$book]:-} ]]; then
            echo "Identificador de projeto repetido entre categorias: $book" >&2
            exit 1
        fi
        projects[$book]=$category
    fi
done <"$out"

if [[ $base != manual && $all != true ]]; then
    if [[ $base =~ ^0+$ ]] || ! git cat-file -e "$base^{commit}" 2>/dev/null; then
        all=true
    else
        git diff --name-only -z --no-renames "$base" "$head" -- >"$out"
        while IFS= read -r -d '' file; do
            case "$file" in
                .github/workflows/acervo.yml)
                    # O leitor valida o catálogo e publica. Só um novo SHA não muda os laboratórios.
                    lines=$(git diff --numstat --no-textconv "$base" "$head" -- "$file")
                    if [[ $lines == $'1\t1\t'"$file" ]]; then
                        status=0
                        git diff --quiet --no-ext-diff --no-textconv -I'^  READER_REVISION: [0-9a-f]{40}$' \
                            "$base" "$head" -- "$file" || status=$?
                        [[ $status == 0 ]] && continue
                        [[ $status == 1 ]] || exit "$status"
                    fi
                    all=true ;;
                .github/laboratorio.sh|.github/validar-livro.sh|.github/selecionar-livros.sh|.github/casos/*|.github/oidc.sh|.github/contratos.sh)
                    all=true ;;
                books/csharp/*/*|books/architecture/*/*)
                    category=${file#books/}
                    category=${category%%/*}
                    book=${file#books/*/}
                    book=${book%%/*}
                    [[ $book =~ ^[a-z0-9]+(-[a-z0-9]+)*$ ]] || continue
                    touched[$book]=1
                    if [[ -z ${projects[$book]:-} ]] && git cat-file -e "$base:books/$category/$book/project" 2>/dev/null &&
                        git cat-file -e "$head:books/$category/$book/book.json" 2>/dev/null; then
                        echo "O livro $book perdeu o projeto de referência." >&2
                        exit 1
                    fi ;;
            esac
        done <"$out"
    fi
fi

shop=false
meetings=false
matrix=
for book in "${!projects[@]}"; do
    [[ $all == true || -n ${touched[$book]:-} ]] || continue
    case "${projects[$book]}/$book" in
        csharp/eshop-on-web) shop=true ;;
        csharp/mymeetings) meetings=true ;;
        *) matrix+="${matrix:+,}\"$book\"" ;;
    esac
done
printf 'shop=%s\nmeetings=%s\nlivros=[%s]\n' "$shop" "$meetings" "$matrix"
