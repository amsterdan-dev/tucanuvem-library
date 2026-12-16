# 15. Integração de ponta a ponta

## Mapa do capítulo

- Exercitar autenticação, rotas e banco na mesma verificação.
- Disputar o mesmo exemplar em duas instâncias da API.
- Repetir uma devolução antiga enquanto outro empréstimo está ativo.

## Teste o que precisa de infraestrutura real

Os testes xUnit continuaram rápidos porque carregam apenas as partes internas. Agora queremos testar o sistema tal como o cliente o vê. Vamos iniciar dois processos ASP.NET Core apontando para a mesma base de laboratório. Assim, os catálogos em memória ou os locks locais seriam incapazes de passar na disputa. O teste usa requisições HTTP e verifica as respostas como um cliente.

## Use um banco só para esta rodada

Na raiz do projeto, suba um Compose com nome diferente do catálogo de trabalho. A porta publicada muda para 55433. O nome do projeto mantém volume, rede e container separados dos arquivos do laboratório principal.

```bash
export CIRCULA_DB_PORT=55433
export ConnectionStrings__Circula='Host=127.0.0.1;Port=55433;Database=circula;Username=circula;Password=circula_local'
export ASPNETCORE_ENVIRONMENT=Development
docker compose -p circula-integracao up -d --wait
dotnet tool restore
dotnet ef database update --project src/Circula.Infrastructure --startup-project src/Circula.Api
```

Os dois processos usam a mesma string de conexão de teste. Exporte `ConnectionStrings__Circula` e `ASPNETCORE_ENVIRONMENT=Development` também nos terminais que iniciarão a API. Pare qualquer instância anterior nas portas 5086 e 5087.

```bash
# Terminal do servidor A
dotnet run --project src/Circula.Api --no-launch-profile -- --urls http://127.0.0.1:5086
```

```bash
# Terminal do servidor B
dotnet run --project src/Circula.Api --no-launch-profile -- --urls http://127.0.0.1:5087
```

Use as credenciais geradas no laboratório de `dotnet user-jwts` do capítulo 14, presentes no terminal onde vai executar o script. A criação de um novo exemplar em cada rodada evita que os registros de tentativas anteriores interfiram.

**Arquivo `scripts/smoke.sh`**

```bash
#!/usr/bin/env bash
set -euo pipefail

: "${READ_TOKEN:?Gere o token reader antes do teste.}"
: "${WRITE_TOKEN:?Gere o token librarian antes do teste.}"
BASE=${BASE:-http://127.0.0.1:5086}
SECOND_BASE=${SECOND_BASE:-http://127.0.0.1:5087}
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
        printf 'Esperava HTTP %s, recebi %s\n' "$expected" "$actual" >&2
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

curl -fsS --max-time 15 "${writer[@]}" "${json[@]}" -d '{"title":"Exemplar do teste"}' \
    "$BASE/books" > "$TMP/book.json"
book=$(jq -er '.id' "$TMP/book.json")
expect 200 "${reader[@]}" "$SECOND_BASE/books/$book"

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

if [[ $(cat "$TMP/a.status") == 201 ]]; then
    old_loan=$(jq -er '.id' "$TMP/a.json")
else
    old_loan=$(jq -er '.id' "$TMP/b.json")
fi

expect 204 -X PUT "${writer[@]}" "$SECOND_BASE/loans/$old_loan/return"
first_return=$(curl -fsS --max-time 15 "${reader[@]}" "$BASE/loans/$old_loan" | jq -er '.returnedAt')

new_id=$(curl -fsS --max-time 15 "${writer[@]}" "${json[@]}" -d "$new_loan" "$BASE/books/$book/loans" | jq -er '.id')
test "$new_id" != "$old_loan"
expect 204 -X PUT "${writer[@]}" "$SECOND_BASE/loans/$old_loan/return"
second_return=$(curl -fsS --max-time 15 "${reader[@]}" "$BASE/loans/$old_loan" | jq -er '.returnedAt')
test "$first_return" = "$second_return"
curl -fsS --max-time 15 "${reader[@]}" "$SECOND_BASE/loans/$new_id" | jq -e 'has("returnedAt") and .returnedAt == null' > /dev/null
expect 204 -X PUT "${writer[@]}" "$SECOND_BASE/loans/$new_id/return"

printf 'OK — autenticação, validação, retirada concorrente e devolução repetida\n'
```

```bash
dotnet test Circula.slnx
bash scripts/smoke.sh
```

| Verificação | O que ela prova |
| --- | --- |
| `401` sem token e com token inválido, e `403` como leitor tentando escrever | A política foi aplicada antes da operação |
| `400` com título vazio e `404` para ID ausente | O contrato distingue validação de ausência |
| Criar no servidor A e ler no B | Os processos compartilham a base no teste |
| Receber `201` e `409` para o mesmo exemplar | As duas respostas preservam a exclusividade |
| Repetir a devolução antiga sem alterar a nova retirada | A operação usa a identidade do empréstimo e mantém o primeiro instante |

Em cada uma das duas chamadas em segundo plano, o shell redireciona o corpo e o código HTTP para arquivos separados. O script usa `wait` para esperar ambas antes de analisar o resultado. Testar a presença dos dois códigos permite que qualquer instância vença. Em seguida, o teste demonstra o efeito da disputa. O exemplar volta a aceitar um empréstimo quando o primeiro é devolvido, e repetir a devolução antiga não interfere com a nova retirada.

O teste passa mesmo se, em certa máquina, o escalonador despachar uma requisição imediatamente antes da outra. O roteiro de duas sessões do [capítulo 13](13%20-%20Transacoes%20e%20concorrencia.md) mostra a contenção de forma controlada e compara confirmação e rollback. O script protege o comportamento que o consumidor espera da API.

## Se falhar

Se a resposta for `401` nas duas instâncias, confira que ambas foram iniciadas em `Development` com a mesma configuração de tokens que está no projeto. Uma resposta `403` na escrita aponta para a role. Se uma instância vê o exemplar e a outra recebe `404`, verifique se ambas apontam para o mesmo banco. Consulte o log do servidor para respostas `500`. A resposta HTTP contém um status, e o log preserva a causa útil para o operador.

Pare as duas APIs. Se você criou a instância `circula-integracao` para este roteiro, descarte o volume dessa instância de teste.

```bash
docker compose -p circula-integracao down --volumes
```
