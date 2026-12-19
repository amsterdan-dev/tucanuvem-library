#!/usr/bin/env bash
set -euo pipefail

: "${READ_TOKEN:?Gere o token reader antes do teste.}"
: "${WRITE_TOKEN:?Gere o token librarian antes do teste.}"
BASE=${BASE:-http://127.0.0.1:5086}
SECOND_BASE=${SECOND_BASE:-http://127.0.0.1:5087}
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

expect 200 "$BASE/health/live"
expect 200 "$SECOND_BASE/health/live"
expect 401 "$BASE/books"
expect 401 -H 'Authorization: Bearer invalido' "$BASE/books"
expect 404 "${reader[@]}" "$BASE/books/aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"
expect 403 "${reader[@]}" "${json[@]}" -d '{"title":"Sem permissão"}' "$BASE/books"
expect 400 "${writer[@]}" "${json[@]}" -d '{"title":"   "}' "$BASE/books"
expect 400 "${writer[@]}" "${json[@]}" -d '{"title":' "$BASE/books"

created=$(curl -sS --max-time 15 -o "$TMP/book.json" -D "$TMP/headers" -w '%{http_code}' \
    "${writer[@]}" "${json[@]}" -d '{"title":"Exemplar do teste"}' "$BASE/books")
if [[ $created != 201 ]]; then
    echo "Cadastro esperava HTTP 201, recebi $created" >&2
    exit 1
fi
book=$(jq -er '.id' "$TMP/book.json")
tr -d '\r' < "$TMP/headers" | grep -Fxiq "Location: /books/$book"
expect 200 "${reader[@]}" "$SECOND_BASE/books/$book"
expect 400 "${reader[@]}" "$BASE/books?limit=101"
expect 400 "${reader[@]}" "$BASE/books?offset=x"
expect 400 "${writer[@]}" "${json[@]}" -d '{"memberCode":"leitor 42"}' "$BASE/books/$book/loans"
expect 403 "${reader[@]}" "${json[@]}" -d "$new_loan" "$SECOND_BASE/books/$book/loans"

borrow() {
    local instance=$1 label=$2
    curl -sS --max-time 15 -o "$TMP/$label.json" -w '%{http_code}\n' \
        "${writer[@]}" "${json[@]}" -d "$new_loan" "$instance/books/$book/loans" > "$TMP/$label.status"
}

borrow "$BASE" a &
pid_a=$!
borrow "$SECOND_BASE" b &
pid_b=$!
wait "$pid_a"
wait "$pid_b"

codes=$(sort "$TMP/a.status" "$TMP/b.status" | paste -sd ' ' -)
if [[ $codes != '201 409' ]]; then
    printf 'A disputa deveria resultar em 201 e 409. Recebi %s\n' "$codes" >&2
    exit 1
fi

winner=a
loser=b
if [[ $(cat "$TMP/b.status") == 201 ]]; then
    winner=b
    loser=a
fi
jq -e '.status == 409 and .detail == "O exemplar já saiu."' "$TMP/$loser.json" > /dev/null
jq -e --arg book "$book" '
    .bookId == $book and (.id | type == "string")
    and (.borrowedAt | type == "string") and has("returnedAt") and .returnedAt == null
    and (has("memberCode") | not)' "$TMP/$winner.json" > /dev/null
old_loan=$(jq -er '.id' "$TMP/$winner.json")

# Mesmo título em outra cópia. As duas retiradas devem poder coexistir.
other_book=$(curl -fsS --max-time 15 "${writer[@]}" "${json[@]}" \
    -d '{"title":"Exemplar do teste"}' "$SECOND_BASE/books" | jq -er '.id')
test "$book" != "$other_book"
other_loan=$(curl -fsS --max-time 15 "${writer[@]}" "${json[@]}" \
    -d "$new_loan" "$BASE/books/$other_book/loans" | jq -er '.id')
test "$other_loan" != "$old_loan"
expect 409 "${writer[@]}" "${json[@]}" -d "$new_loan" "$SECOND_BASE/books/$book/loans"

receipt() {
    curl -fsS --max-time 15 "${reader[@]}" "$1/loans/$2" |
        jq -ceS --arg id "$2" --arg book "$3" '
            select(.id == $id and .bookId == $book and has("returnedAt")
              and (.borrowedAt | type == "string") and (has("memberCode") | not))'
}

test "$(receipt "$SECOND_BASE" "$old_loan" "$book")" = "$(jq -cS . "$TMP/$winner.json")"
other_before=$(receipt "$BASE" "$other_loan" "$other_book")
jq -e '.returnedAt == null' <<<"$other_before" > /dev/null

expect 403 -X PUT "${reader[@]}" "$BASE/loans/$old_loan/return"
expect 204 -X PUT "${writer[@]}" "$SECOND_BASE/loans/$old_loan/return"
first_return=$(receipt "$BASE" "$old_loan" "$book")
jq -e '.returnedAt | type == "string"' <<<"$first_return" > /dev/null

new_id=$(curl -fsS --max-time 15 "${writer[@]}" "${json[@]}" -d "$new_loan" "$BASE/books/$book/loans" | jq -er '.id')
test "$new_id" != "$old_loan"
test "$new_id" != "$other_loan"
before=$(receipt "$BASE" "$new_id" "$book")
jq -e '.returnedAt == null' <<<"$before" > /dev/null
expect 204 -X PUT "${writer[@]}" "$SECOND_BASE/loans/$old_loan/return"
test "$first_return" = "$(receipt "$BASE" "$old_loan" "$book")"
test "$before" = "$(receipt "$SECOND_BASE" "$new_id" "$book")"
test "$other_before" = "$(receipt "$SECOND_BASE" "$other_loan" "$other_book")"
expect 409 "${writer[@]}" "${json[@]}" -d "$new_loan" "$SECOND_BASE/books/$book/loans"
expect 204 -X PUT "${writer[@]}" "$SECOND_BASE/loans/$new_id/return"
expect 204 -X PUT "${writer[@]}" "$BASE/loans/$other_loan/return"

printf 'OK — dois exemplares, três recibos e devolução repetida\n'
