#!/usr/bin/env bash
set -euo pipefail

: "${READ_TOKEN:?Gere o token reader antes do teste.}"
: "${WRITE_TOKEN:?Gere o token librarian antes do teste.}"
BASE=${BASE:-http://127.0.0.1:5086}
SECOND_BASE=${SECOND_BASE:-http://127.0.0.1:5087}
BASE=${BASE%/}
SECOND_BASE=${SECOND_BASE%/}
if [[ $BASE == "$SECOND_BASE" ]]; then
    echo 'Use endereços distintos para as duas instâncias.' >&2
    exit 1
fi
TMP="$(mktemp -d)"
trap 'rm -r -- "$TMP"' EXIT

status() {
    curl -sS --max-time 15 -o /dev/null -w '%{http_code}' "$@"
}

expect() {
    local expected=$1
    shift
    local actual
    actual=$(status "$@")
    if [[ $actual != "$expected" ]]; then
        printf '%s esperava HTTP %s, recebi %s\n' "${!#}" "$expected" "$actual" >&2
        return 1
    fi
}

reader=(-H "Authorization: Bearer $READ_TOKEN")
writer=(-H "Authorization: Bearer $WRITE_TOKEN")
json=(-H 'Content-Type: application/json')
new_loan='{"memberCode":"LEITOR-42"}'
rival='{"memberCode":"LEITOR-87"}'
verde='{"memberCode":"LEITOR-63"}'
seguinte='{"memberCode":"LEITOR-84"}'

catalog() {
    curl -fsS --max-time 15 "${reader[@]}" "$1/books?offset=$2&limit=$3" |
        jq -ceS 'map({id,title})'
}

expect 200 "$BASE/health/live"
expect 200 "$SECOND_BASE/health/live"
expect 401 "$BASE/books"
expect 401 -H 'Authorization: Bearer invalido' "$BASE/books"
absent=aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa
expect 404 "${reader[@]}" "$BASE/books/$absent"
expect 404 "${writer[@]}" "${json[@]}" -d "$new_loan" "$SECOND_BASE/books/$absent/loans"
prior=$(catalog "$BASE" 0 100)
expect 403 "${reader[@]}" "${json[@]}" -d '{"title":"Sem permissão"}' "$BASE/books"
test "$prior" = "$(catalog "$SECOND_BASE" 0 100)"
expect 400 "${writer[@]}" "${json[@]}" -d '{"title":"   "}' "$BASE/books"
expect 400 "${writer[@]}" "${json[@]}" -d '{"title":' "$BASE/books"
expect 400 "${writer[@]}" "${json[@]}" -d '{"title":null}' "$BASE/books"
expect 400 "${writer[@]}" "${json[@]}" -d '{"title":"A\u0000B"}' "$BASE/books"
expect 400 "${writer[@]}" "${json[@]}" -d "$(jq -nc '{title: ("📚" * 100 + "A")}')" "$BASE/books"
title=$(jq -nr '"📚" * 100')
registration=$(jq -nc --arg title "$title" '{title: $title}')

created=$(curl -sS --max-time 15 -o "$TMP/book.json" -D "$TMP/headers" -w '%{http_code}' \
    "${writer[@]}" "${json[@]}" -d "$registration" "$BASE/books")
if [[ $created != 201 ]]; then
    echo "Cadastro esperava HTTP 201, recebi $created" >&2
    exit 1
fi
book=$(jq -er '.id' "$TMP/book.json")
tr -d '\r' < "$TMP/headers" | grep -Fxiq "Location: /books/$book"
curl -fsS --max-time 15 "${reader[@]}" "$SECOND_BASE/books/$book" |
    jq -e --arg book "$book" --arg title "$title" '.id == $book and .title == $title' > /dev/null
expect 400 "${reader[@]}" "$BASE/books?limit=0"
expect 400 "${reader[@]}" "$BASE/books?limit=101"
expect 400 "${reader[@]}" "$BASE/books?offset=-1"
expect 200 "${reader[@]}" "$BASE/books?offset=10000"
expect 400 "${reader[@]}" "$BASE/books?offset=10001"
expect 400 "${reader[@]}" "$BASE/books?offset=x"
expect 400 "${writer[@]}" "${json[@]}" -d '{"memberCode":"leitor 42"}' "$BASE/books/$book/loans"
expect 403 "${reader[@]}" "${json[@]}" -d "$new_loan" "$SECOND_BASE/books/$book/loans"
expect 400 "${writer[@]}" "${json[@]}" -d '{"memberCode":"LEITOR-42","memberCode":"LEITOR-87"}' "$SECOND_BASE/books/$book/loans"

borrow() {
    local instance=$1 label=$2 pedido=$3
    curl -sS --max-time 15 -D "$TMP/$label.headers" -o "$TMP/$label.json" -w '%{http_code}\n' \
        "${writer[@]}" "${json[@]}" -d "$pedido" "$instance/books/$book/loans" > "$TMP/$label.status"
}

borrow "$BASE" a "$new_loan" &
pid_a=$!
borrow "$SECOND_BASE" b "$rival" &
pid_b=$!
wait "$pid_a"
wait "$pid_b"

codes=$(sort "$TMP/a.status" "$TMP/b.status" | paste -sd ' ' -)
if [[ $codes != '201 409' ]]; then
    printf 'A disputa deveria resultar em 201 e 409. Recebi %s\n' "$codes" >&2
    exit 1
fi

winner=a
winner_code=LEITOR-42
loser=b
if [[ $(cat "$TMP/b.status") == 201 ]]; then
    winner=b
    winner_code=LEITOR-87
    loser=a
fi
jq -e '.status == 409 and .detail == "O exemplar já saiu."' "$TMP/$loser.json" > /dev/null
jq -e --arg book "$book" '
    .bookId == $book and (.id | type == "string")
    and (.borrowedAt | type == "string") and has("returnedAt") and .returnedAt == null
    and (has("memberCode") | not)' "$TMP/$winner.json" > /dev/null
old_loan=$(jq -er '.id' "$TMP/$winner.json")
if ! tr -d '\r' < "$TMP/$winner.headers" | grep -Fxi "Location: /loans/$old_loan" > /dev/null; then
    echo 'Location deve apontar para o recibo vencedor.' >&2
    exit 1
fi

# Mesmo título em outra cópia. As duas retiradas devem poder coexistir.
other_book=$(curl -fsS --max-time 15 "${writer[@]}" "${json[@]}" \
    -d "$registration" "$SECOND_BASE/books" | jq -er '.id')
test "$book" != "$other_book"
expected_page=$(jq -cS --arg a "$book" --arg b "$other_book" --arg title "$title" '
    . + [($a,$b) | {id:., title:$title}] | sort_by(.id)' <<<"$prior")
actual_page=$(catalog "$BASE" 0 100)
if [[ "$actual_page" != "$expected_page" ]]; then
    echo 'O catálogo perdeu ou alterou um exemplar.' >&2
    exit 1
fi
pages=$( { catalog "$BASE" 0 1; catalog "$SECOND_BASE" 1 1; } | jq -csS '.')
if [[ "$pages" != "$(jq -cS '[.[:1], .[1:2]]' <<<"$expected_page")" ]]; then
    echo 'Confira a ordem e os limites das duas páginas.' >&2
    exit 1
fi
other_loan=$(curl -fsS --max-time 15 "${writer[@]}" "${json[@]}" \
    -d "$verde" "$BASE/books/$other_book/loans" | jq -er '.id')
test "$other_loan" != "$old_loan"
expect 409 "${writer[@]}" "${json[@]}" -d "$new_loan" "$SECOND_BASE/books/$book/loans"

receipt() {
    curl -fsS --max-time 15 "${reader[@]}" "$1/loans/$2" |
        jq -ceS --arg id "$2" --arg book "$3" '
            select(.id == $id and .bookId == $book and has("returnedAt")
              and (.borrowedAt | type == "string") and (has("memberCode") | not))'
}

test "$(receipt "$SECOND_BASE" "$old_loan" "$book")" = "$(jq -cS . "$TMP/$winner.json")"
expect 401 "$BASE/loans/$old_loan"
expect 404 "${reader[@]}" "$BASE/loans/$absent"
expect 404 -X PUT "${writer[@]}" "$SECOND_BASE/loans/$absent/return"
other_before=$(receipt "$BASE" "$other_loan" "$other_book")
jq -e '.returnedAt == null' <<<"$other_before" > /dev/null

expect 403 -X PUT "${reader[@]}" "$BASE/loans/$old_loan/return"
if [[ "$(receipt "$SECOND_BASE" "$old_loan" "$book")" != "$(jq -cS . "$TMP/$winner.json")" ]]; then
    echo 'O recibo mudou depois da devolução recusada.' >&2
    exit 1
fi
expect 204 -X PUT "${writer[@]}" "$SECOND_BASE/loans/$old_loan/return"
first_return=$(receipt "$BASE" "$old_loan" "$book")
jq -e '.returnedAt | type == "string"' <<<"$first_return" > /dev/null
if [[ $(jq -cS 'del(.returnedAt)' <<<"$first_return") != "$(jq -cS 'del(.returnedAt)' "$TMP/$winner.json")" ]]; then
    echo 'A primeira devolução alterou outros campos do recibo.' >&2
    exit 1
fi

new_id=$(curl -fsS --max-time 15 "${writer[@]}" "${json[@]}" -d "$seguinte" "$BASE/books/$book/loans" | jq -er '.id')
test "$new_id" != "$old_loan"
test "$new_id" != "$other_loan"
before=$(receipt "$BASE" "$new_id" "$book")
jq -e '.returnedAt == null' <<<"$before" > /dev/null
expect 204 -X PUT "${writer[@]}" "$SECOND_BASE/loans/$old_loan/return"
if [[ "$first_return" != "$(receipt "$BASE" "$old_loan" "$book")" ]]; then
    echo 'Confira a primeira devolução do azul.' >&2
    exit 1
fi
if [[ "$before" != "$(receipt "$SECOND_BASE" "$new_id" "$book")" ]]; then
    echo 'Confira a nova retirada do azul.' >&2
    exit 1
fi
if [[ "$other_before" != "$(receipt "$SECOND_BASE" "$other_loan" "$other_book")" ]]; then
    echo 'Confira o recibo e o exemplar verde.' >&2
    exit 1
fi
expect 409 "${writer[@]}" "${json[@]}" -d "$new_loan" "$SECOND_BASE/books/$book/loans"
original=$(jq -er '.returnedAt' <<<"$first_return")
audit() {
    dotnet run --file scripts/Conferir.cs -- "$old_loan" "$winner_code" "$other_loan" \
        "$new_id" "$book" "$1" "$other_book" "$original"
}
audit 2
expect 204 -X PUT "${writer[@]}" "$SECOND_BASE/loans/$new_id/return"
expect 204 -X PUT "${writer[@]}" "$BASE/loans/$other_loan/return"
audit 0

printf 'OK — dois exemplares, três recibos e devolução repetida\n'
