#!/usr/bin/env bash
set -euo pipefail
script="$(cd "$(dirname "$0")" && pwd)/selecionar-livros.sh"
publish="$(dirname "$script")/precisa-publicar.sh"
lab=$(mktemp -d)
trap 'rm -r -- "$lab"' EXIT
cd "$lab"
git init -q
git config user.name 'Teste de seleção'
git config user.email 'teste@example.invalid'
commit() {
    git add -A
    git commit -qm etapa
}
expect() {
    local actual
    actual=$(bash "$script" "$1" HEAD "${5:-false}")
    [[ $actual == "$(printf 'shop=%s\nmeetings=%s\nlivros=%s' "$2" "$3" "$4")" ]] ||
        { echo "Seleção inesperada $actual" >&2; exit 1; }
}
for b in eshop-on-web mymeetings amostra; do
    mkdir -p "books/csharp/$b/"{pt-br/arquivos,project}
    touch "books/csharp/$b/"{book.json,project/m}
done
commit
mkdir -p docs
touch docs/guia.md
commit
expect HEAD^ false false '[]'
expect manual false false '[]'
expect manual true true '["amostra"]' true
expect 0000000000000000000000000000000000000000 true true '["amostra"]'
touch 'books/csharp/amostra/pt-br/01 - Ação.md'
commit
expect HEAD^ false false '["amostra"]'
touch books/csharp/eshop-on-web/pt-br/arquivos/a.tar.gz
commit
expect HEAD^ true false '[]'
git mv 'books/csharp/amostra/pt-br/01 - Ação.md' books/csharp/mymeetings/pt-br/mudou.md
commit
expect HEAD^ false true '["amostra"]'
expect HEAD~2 true true '["amostra"]'
echo x >books/csharp/amostra/project/m
commit
expect HEAD^ false false '["amostra"]'
git rm -q books/csharp/eshop-on-web/pt-br/arquivos/a.tar.gz
commit
expect HEAD^ true false '[]'
mkdir -p .github
touch .github/validar-livro.sh
commit
expect HEAD^ true true '["amostra"]'
git rm -q books/csharp/amostra/project/m
commit
if bash "$script" HEAD^ HEAD >/dev/null 2>&1; then exit 1; fi
git rm -q books/csharp/amostra/book.json
commit
expect HEAD~2 false false '[]'
mkdir -p books/csharp/novo/project
touch books/csharp/novo/{book.json,project/compose.editorial.yaml}
commit
expect HEAD^ false false '["novo"]'
echo 'Seleção por livro conferida.'
mkdir -p .agents/skills/margem-book
touch .agents/skills/margem-book/SKILL.md
commit
[[ $(bash "$publish" HEAD^ HEAD) == false ]]
expect HEAD^ false false '[]'
touch .agents/skills/margem-book/programa.sh
commit
[[ $(bash "$publish" HEAD^ HEAD) == true ]]
git mv .agents/skills/margem-book/SKILL.md docs/ajuda.md
commit
[[ $(bash "$publish" HEAD^ HEAD) == false ]]
git mv docs/ajuda.md books/csharp/novo/aula.md
commit
[[ $(bash "$publish" HEAD^ HEAD) == true ]]
