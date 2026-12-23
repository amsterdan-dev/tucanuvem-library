# 15. Integração de ponta a ponta

## Mapa do capítulo

- Exercitar autenticação, rotas e banco na mesma verificação.
- Disputar o mesmo exemplar em duas instâncias da API.
- Repetir uma devolução antiga enquanto outro empréstimo está ativo.

## Teste o que precisa de infraestrutura real

Os testes xUnit continuaram rápidos porque carregam apenas as partes internas. Agora queremos testar o sistema tal como o cliente o vê. Vamos iniciar dois processos ASP.NET Core apontando para a mesma base de laboratório. Se o cadastro existisse apenas na memória de um servidor, a consulta pelo outro já falharia antes da disputa. Uma trava local com banco compartilhado poderia parecer suficiente numa rodada em que os pedidos chegassem em sequência. O ensaio de duas sessões do capítulo 13 complementa essa prova. Antes de rodar, anote sua previsão. Se A emprestar o livro, B deverá conseguir devolvê-lo? Se o leitor o levar de novo e o primeiro pedido de devolução chegar atrasado, qual empréstimo deve continuar ativo? O script vai conferir os dois recibos.

## Separe os dados de estudo dos dados de teste

Imagine que o seu catálogo já tenha cem livros. Se o teste começar cadastrando outros dois, como saber se um colega conseguiria reproduzir a disputa com um banco vazio? Use um projeto Compose separado. Antes de executar os testes, vamos guardar o número e o título de um exemplar real da nossa bancada. Uma consulta à lista, sozinha, seria enganosa. O servidor poderia devolver outro livro com o mesmo título.

### Consulta do catálogo de estudo

Se terminou o laboratório do emissor no capítulo 14, você já encerrou a API e descartou as variáveis daquela sessão. Vamos retomar o ambiente de desenvolvimento. Abra dois terminais na pasta do projeto. Comece em B, na máquina.

```bash
# Máquina B
docker compose up -d --wait dev postgres
docker compose exec dev bash
```

Em B, crie uma credencial de leitura **antes** de iniciar a API. O comando do SDK grava a configuração necessária à validação. Deixe B aberto e guarde a credencial só na variável local.

```bash
# dev B
READ_TOKEN=$(dotnet user-jwts create --project src/Circula.Api --name reader --audience circula-local --output token)
BASE=http://127.0.0.1:5086
```

Em A, na máquina, inicie a API. Escolha o comando completo ou o atalho, uma única vez.

```bash
# Máquina A
docker compose exec dev dotnet run --project src/Circula.Api --no-launch-profile -- --urls http://0.0.0.0:5086
# Alternativa para a mesma operação
# ./m run
```

Depois de `Now listening on`, em B, identifique a cópia. Para retomar uma verificação de outro dia, substitua a primeira atribuição por `ID_ESTUDO='…'` com o identificador anotado em vez das reticências.

```bash
# dev B
ID_ESTUDO=$(curl -fsS -H "Authorization: Bearer $READ_TOKEN" "$BASE/books?limit=1" | jq -er '.[0].id')
curl -fsS -w '\nHTTP %{http_code}\n' -H "Authorization: Bearer $READ_TOKEN" "$BASE/books/$ID_ESTUDO"
```

Espere `200`. Anote o ID e o título fora do terminal. Nunca anote o token. Se não houver exemplar, a primeira consulta não obterá um ID. Nesse caso, faça primeiro um cadastro autorizado como no capítulo 14. Se o serviço não conseguir abrir as tabelas, confira as migrations do capítulo 11. Encerre a API com Ctrl+C em A. Em B rode `unset READ_TOKEN` e depois `exit`. O banco continua no volume de estudo.

### Uma instalação só para o ensaio

**Arquivo `compose.test.yaml`**

```yaml
services:
  banco-teste:
    image: postgres:18.7-alpine
    environment:
      POSTGRES_DB: circula
      POSTGRES_USER: circula
      POSTGRES_PASSWORD: circula_local
    tmpfs:
      - /var/lib/postgresql
    healthcheck:
      test: ["CMD-SHELL", "pg_isready -h 127.0.0.1 -U circula -d circula"]
      interval: 2s
      timeout: 2s
      retries: 20

  testes:
    build: ./dev
    init: true
    user: "${DEV_UID:-1000}:${DEV_GID:-1000}"
    depends_on:
      banco-teste:
        condition: service_healthy
    volumes:
      - .:/fonte:ro
    environment:
      ASPNETCORE_ENVIRONMENT: Development
      ConnectionStrings__Circula: "Host=banco-teste;Database=circula;Username=circula;Password=circula_local"
    command: ["bash", "/fonte/scripts/integracao.sh"]
```

Em Linux, o serviço `testes` usa os mesmos `DEV_UID` e `DEV_GID` que você conferiu no capítulo 1. Se a leitura de `/fonte` falhar, compare `id -u` e `id -g` com o campo `user` em `docker compose -f compose.test.yaml config` antes de alterar permissões.

O banco de teste mantém seus arquivos em `tmpfs`. Ao parar esse container, os dados da rodada desaparecem. Os serviços de teste não publicam portas. O container `testes` recebe a pasta do estudante em `/fonte`, somente para leitura. Ele cria uma cópia temporária para o SDK poder gerar chaves, alterar arquivos de configuração e compilar sem afetar seu trabalho.

O banco recebe o nome `banco-teste`. Os dois servidores ASP.NET Core rodam como **processos separados** dentro de `testes`. Cada um tem seu próprio estado em memória. O cliente também roda ali e usa `127.0.0.1` para falar com os servidores. Quem precisa atravessar a rede do Docker para acessar o PostgreSQL são os dois servidores.

## Quem realmente levou o livro?

A API omite o código de quem levou o exemplar. Isso protege o campo na resposta, mas também impede o cliente de perceber um erro possível. Se o sistema gravar sempre o código da primeira pessoa da fila, todos os recibos ainda poderão parecer corretos.

Separe duas verificações. O cliente vai conferir respostas e repetir operações. Um programa de conferência, exclusivo do banco descartável do teste, vai comparar as gravações com os três pedidos aceitos. Os códigos são fictícios. Nenhum deles precisa aparecer no recibo ou no log.

Crie a pasta `scripts`. Retome o programa de arquivo único do capítulo 2. A [diretiva `#:project`](https://learn.microsoft.com/en-us/dotnet/core/sdk/file-based-apps) aponta para o projeto que já usa Npgsql. Assim a pequena conferência pode consultar o PostgreSQL sem instalar o cliente na máquina.

**Arquivo `scripts/Conferir.cs`**

```csharp
#:project ../src/Circula.Infrastructure/Circula.Infrastructure.csproj
using Npgsql;

var connection = Environment.GetEnvironmentVariable("ConnectionStrings__Circula");
await using var db = new NpgsqlConnection(connection);
await db.OpenAsync();
await using var index = new NpgsqlCommand("""
    select exists (
        select 1 from pg_index
        where indrelid = 'loans'::regclass
          and indexrelid = to_regclass('ix_loans_borrowed_at')
          and indisvalid and indpred is null and indnkeyatts = 1
          and pg_get_indexdef(indexrelid, 1, true) = 'borrowed_at'
    )
    """, db);
if (await index.ExecuteScalarAsync() is not true)
    throw new InvalidOperationException("Confira o índice de loans(borrowed_at) da segunda migration.");

await using var cmd = new NpgsqlCommand("""
    select count(*) = 3
       and count(*) filter (where returned_at is null) = $6
       and count(*) filter (where id = $1 and book_id = $5 and member_code = $2 and returned_at = $8) = 1
       and count(*) filter (where id = $3 and book_id = $7 and member_code = 'LEITOR-63') = 1
       and count(*) filter (where id = $4 and book_id = $5 and member_code = 'LEITOR-84') = 1
    from loans where book_id in ($5, $7)
    """, db);
cmd.Parameters.AddWithValue(Guid.Parse(args[0]));
cmd.Parameters.AddWithValue(args[1]);
cmd.Parameters.AddWithValue(Guid.Parse(args[2]));
cmd.Parameters.AddWithValue(Guid.Parse(args[3]));
cmd.Parameters.AddWithValue(Guid.Parse(args[4]));
cmd.Parameters.AddWithValue(int.Parse(args[5]));
cmd.Parameters.AddWithValue(Guid.Parse(args[6]));
cmd.Parameters.AddWithValue(DateTimeOffset.Parse(args[7], System.Globalization.CultureInfo.InvariantCulture)
    .ToUniversalTime());
if (await cmd.ExecuteScalarAsync() is not true)
    throw new InvalidOperationException("Confira o leitor e o estado de cada empréstimo.");
Console.WriteLine($"Banco conferido. Três retiradas, {args[5]} em aberto.");
```

Os argumentos do programa começam no índice zero. Os parâmetros posicionais do SQL começam em `$1`. O primeiro par identifica o recibo vencedor e o código de quem venceu. `$3` é o recibo do verde, `$4` é a nova retirada do azul e `$5` e `$7` identificam os dois exemplares. `$6` traz o total esperado de empréstimos ativos. `$8` é o instante da primeira devolução, lido do recibo e convertido para UTC. Comparar esse valor depois das outras devoluções detecta uma atualização que tenha trocado a hora original. Os identificadores dos exemplares limitam a conferência à rodada atual.

Conte nos dedos. A primeira saída já foi devolvida. O verde e a segunda saída do azul continuam fora. São três linhas e duas ativas. Depois das últimas devoluções, ainda são três linhas, agora sem nenhuma ativa. Um total de três por si só também aceitaria dois códigos de leitor trocados. Por isso cada `FILTER` conta uma combinação específica.

A primeira consulta olha o catálogo interno do PostgreSQL. `pg_index` descreve os índices e `to_regclass` procura um objeto pelo nome. O teste exige um índice válido de uma chave sobre `loans(borrowed_at)`, sem filtro. Por que conferir isso se a migration está registrada? Imagine que alguém tenha apagado a criação do índice de `Up`, mas preservado a descrição do modelo. O histórico pode registrar a execução sem o efeito esperado.

## Escreva o teste como um cliente

Antes de ler a solução, escolha qual código HTTP deve aparecer uma única vez na disputa e qual campo precisa permanecer intacto depois de duas devoluções.

Salve os dois scripts Bash deste capítulo com finais de linha **LF**, inclusive se estiver editando no Windows para rodar no WSL. O Bash pode interpretar o caractere extra de um arquivo CRLF como parte do comando.

**Arquivo `scripts/smoke.sh`**

```bash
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
```

### Teste os dois lados do limite

Se a API rejeitasse todos os títulos a partir de 200 unidades UTF-16, ainda recusaria 201. O que falta provar? O script usa `jq` para construir um título com cem 📚, cada um ocupando duas unidades. Com mais um `A`, a API deve recusar o pedido. Sem o `A`, deve cadastrar e devolver o título inteiro na leitura pela outra instância. `--arg` entrega o título ao filtro como texto. Usamos o mesmo título nos dois exemplares para que só os identificadores os distingam.

Compare também dois pedidos de retirada com credencial de escrita e código de leitor válido. Para um exemplar inexistente, espere 404. Para um exemplar cadastrado que já saiu, espere 409. Uma tentativa sem permissão pararia antes dessa decisão.

### Uma recusa que pode enganar

Antes da disputa, a segunda instância recebe os dois códigos no mesmo corpo. Os dois são válidos e a credencial permite escrever. Com um token de leitura, `403` esconderia a questão. Com o exemplar já fora, `409` também poderia esconder a gravação que o programa tentou fazer.

Depois de recusar o corpo com códigos repetidos, a API deve permitir que um dos dois balcões vença a disputa. Se a resposta foi `400` mas o banco guardou uma retirada, os dois balcões vão encontrar o exemplar ocupado. A contagem final também denunciaria uma linha extra.

## Uma resposta certa para o livro errado

Cubra as últimas linhas do script. O balcão A registrou uma retirada do exemplar azul e o B recebeu um conflito. Outro leitor levou o exemplar verde do mesmo título. Agora o azul volta e sai novamente. Qual número deve acompanhar a devolução que ficou presa na rede?

| Momento | Recibo do azul na primeira saída | Recibo do verde | Novo recibo do azul |
| --- | --- | --- | --- |
| Dois livros fora | Aberto | Aberto | Ainda não existe |
| Azul voltou e saiu outra vez | Fechado | Aberto | Aberto |
| A devolução antiga chega de novo | Mesmo fechamento | Ainda aberto | Ainda aberto |

O balcão A tenta emprestar para `LEITOR-42` e B para `LEITOR-87`. O teste descobre quem venceu pelo status e espera esse código na gravação. `LEITOR-63` leva a outra cópia e `LEITOR-84` faz a segunda retirada do azul. Não confunda a pessoa que recebe o livro com a funcionária autorizada a registrar a saída.

**Por que conferir o recibo logo após o 403?** Suponha que o sistema registrasse a devolução e só então devolvesse uma recusa. Uma segunda devolução autorizada retornaria 204 de qualquer maneira. Se esperássemos até esse momento para consultar o recibo, o defeito passaria despercebido. Por isso o teste exige o recibo original inteiro entre as duas chamadas.

Antes dos cadastros, `prior` guarda a página inicial. O catálogo de teste começa vazio e recebe dois exemplares em cada uma das duas rodadas. A página de cem itens cobre todos eles neste ensaio isolado. Somamos à fotografia os dois cadastros esperados e ordenamos pelos identificadores. Em seguida comparamos os dois primeiros registros dessa previsão com duas páginas de um item, pedidas a servidores diferentes. Se o servidor ignorar `offset`, a primeira cópia aparecerá duas vezes. Preserve os limites das páginas. Se você juntar os resultados, `[[A,B],[]]` e `[[A],[B]]` acabam iguais. Só o segundo par respeita o limite de um item por página.

O seletor `receipt` confere o número do recibo e o exemplar solicitado. `jq -cS` escreve o objeto em uma linha com as chaves em ordem. Assim podemos comparar os campos inteiros antes e depois sem depender da ordem em que foram escritos. `-e` faz a consulta falhar se não encontrar a combinação pedida.

## O relógio voltou cinco minutos

Como testar isso sem alterar a hora do computador? Entregue os instantes diretamente aos adaptadores. Faça uma retirada ao meio-dia, devolva às 12h10 e tente retirar às 12h05. Antes de continuar, preveja o resultado de uma tentativa às 12h10 se a anterior tiver deixado uma linha ativa por engano.

Agora pense no caminho de volta. A API usa a hora real e o adaptador pode receber a hora que escolhermos. Grave os recibos de teste com a data de amanhã em UTC. Se a API tentar devolver hoje o que só será retirado amanhã, que resposta deve chegar ao cliente? E se a devolução já tiver sido registrada?

A primeira diretiva desativa a compilação nativa antecipada neste programa de arquivo único. O EF Core monta o modelo em tempo de execução. A segunda diretiva traz o projeto de infraestrutura. Use apenas o banco descartável do ensaio.

**Arquivo `scripts/Relogio.cs`**

```csharp
#:property PublishAot=false
#:project ../src/Circula.Infrastructure/Circula.Infrastructure.csproj
using System.Net;
using System.Net.Http.Json;
using Circula.Application.Circulation;
using Circula.Domain.Catalog;
using Circula.Domain.Circulation;
using Circula.Infrastructure;
using Circula.Infrastructure.Circulation;
using Microsoft.EntityFrameworkCore;

var connection = Environment.GetEnvironmentVariable("ConnectionStrings__Circula");
var options = new DbContextOptionsBuilder<CirculaDb>().UseNpgsql(connection).Options;
await using var db = new CirculaDb(options);
var book = new Book(Guid.NewGuid(), "O relógio do balcão");
db.Books.Add(book);
await db.SaveChangesAsync();
var memory = new MemoryCatalog();
await memory.AddAsync(book, default);

var noon = new DateTimeOffset(DateTime.UtcNow.Date.AddDays(1).AddHours(12));
var returned = noon.AddMinutes(10);
foreach (var store in new ILoanStore[] { memory, new PostgresLoanStore(db) })
{
    var first = new Loan(Guid.NewGuid(), book.Id, "A", noon);
    if ((await store.TryBorrowAsync(first, default)).Status != BorrowStatus.Created ||
        await store.ReturnAsync(first.Id, returned, default) != ReturnStatus.Returned)
        throw new InvalidOperationException("Confira a retirada e a devolução de controle.");

    var early = new Loan(Guid.NewGuid(), book.Id, "B", noon.AddMinutes(5));
    var rejected = await store.TryBorrowAsync(early, default);
    if (rejected.Status != BorrowStatus.InvalidClock || rejected.Receipt is not null ||
        await store.FindAsync(early.Id, default) is not null)
        throw new InvalidOperationException("A retirada das 12h05 deveria ser recusada sem recibo.");

    var next = new Loan(Guid.NewGuid(), book.Id, "C", returned);
    var accepted = await store.TryBorrowAsync(next, default);
    var expected = new LoanReceipt(next.Id, book.Id, returned, null);
    if (accepted.Status != BorrowStatus.Created || accepted.Receipt != expected ||
        await store.FindAsync(next.Id, default) != expected)
        throw new InvalidOperationException("A retirada das 12h10 deveria gerar um recibo em aberto.");

    if (await store.ReturnAsync(next.Id, noon, default) != ReturnStatus.InvalidClock ||
        await store.FindAsync(next.Id, default) != expected)
        throw new InvalidOperationException("Uma devolução antecipada alterou o recibo ou não foi recusada.");

    if (store is PostgresLoanStore)
        await CheckHttpAsync(store, expected);

    Console.WriteLine($"OK — {store.GetType().Name} recusou 12h05 e aceitou 12h10.");
}

static async Task CheckHttpAsync(ILoanStore store, LoanReceipt open)
{
    var address = new Uri(Environment.GetEnvironmentVariable("BASE")!);
    if (!address.IsLoopback)
        throw new InvalidOperationException("Use a API local do ensaio.");
    using var client = new HttpClient { BaseAddress = address, Timeout = TimeSpan.FromSeconds(15) };
    client.DefaultRequestHeaders.Authorization = new("Bearer", Environment.GetEnvironmentVariable("WRITE_TOKEN"));

    var path = $"/loans/{open.Id}/return";
    using var earlyReturn = await client.PutAsync(path, null);
    if (earlyReturn.StatusCode != HttpStatusCode.Conflict ||
        await store.FindAsync(open.Id, default) != open)
        throw new InvalidOperationException($"PUT antecipado esperava 409 e recibo aberto. HTTP {(int)earlyReturn.StatusCode}.");

    if (await store.ReturnAsync(open.Id, open.BorrowedAt, default) != ReturnStatus.Returned)
        throw new InvalidOperationException("Falhou a devolução no instante da retirada.");
    var closed = open with { ReturnedAt = open.BorrowedAt };
    using var repeat = await client.PutAsync(path, null);
    if (repeat.StatusCode != HttpStatusCode.NoContent ||
        await store.FindAsync(open.Id, default) != closed)
        throw new InvalidOperationException("Repetir a devolução deveria preservar o recibo e responder 204.");

    using var earlyLoan = await client.PostAsJsonAsync(
        $"/books/{open.BookId}/loans", new { memberCode = "D" });
    if (earlyLoan.StatusCode != HttpStatusCode.Conflict)
        throw new InvalidOperationException($"POST antecipado esperava 409. HTTP {(int)earlyLoan.StatusCode}.");
    Console.WriteLine("OK — PUT antecipado 409, repetição 204 e POST antecipado 409.");
}
```

A tentativa antecipada precisa falhar sem deixar recibo. Na fronteira exata, compare o recibo devolvido pelo método com o que uma nova consulta encontra. O `record` permite comparar os campos por valor. Este ensaio controla os instantes e a ordem das chamadas. A espera entre transações foi testada separadamente no capítulo 13.

Em `CheckHttpAsync`, o cliente conversa com a API local que o próximo script inicia. `BASE` contém o endereço e `WRITE_TOKEN` dá permissão de escrita durante o teste. Só o PostgreSQL é compartilhado com a API. O catálogo em memória pertence ao processo deste programa.

O objeto `HttpClient` faz aqui o papel do curl. Confira a propriedade `IsLoopback` antes de usar o endereço local. O cabeçalho de autorização vale para as três chamadas. Em `PutAsync`, o segundo argumento é `null` porque o endereço já identifica o empréstimo. Em `PostAsJsonAsync`, o cliente transforma o objeto com o código do leitor em JSON.

1. O primeiro PUT deve receber 409. Leia de novo o recibo para conferir que ele continua aberto.
2. Feche o empréstimo pelo adaptador na hora exata da retirada. A expressão `with` cria a cópia que esperamos encontrar com `ReturnedAt` preenchido. Ao repetir o mesmo PUT, espere 204 e a mesma hora. A devolução já aconteceu.
3. O POST tenta uma nova retirada antes da devolução registrada. Espere 409. O relógio do computador continuou intacto durante a experiência.

## Prepare a rodada

Quem chama `smoke.sh`? O próximo script junta as ferramentas que você já usou nos capítulos 7, 11 e 14. Acompanhe as etapas antes de executá-lo.

1. Copiar os fontes e criar dois tokens exclusivos deste container.
2. Compilar a solução, executar os 17 testes e conferir o modelo e o banco novo.
3. Iniciar dois processos com porta `0`. O sistema escolhe portas livres. O script lê os endereços dos logs e aguarda as APIs responderem.
4. Conferir o documento OpenAPI, executar duas rodadas e provocar um erro de configuração. Se os dois endereços forem iguais, o teste deve parar.
5. Testar os horários nos dois adaptadores. Ao sair, encerrar os processos e remover a cópia. No próximo capítulo acrescentaremos a prova de prontidão ao ensaio.

O `touch` cria um arquivo vazio antes de iniciar cada instância. Como os processos avançam em paralelo, a primeira leitura pode ocorrer antes de a API escrever no log. Nesse caso, o laço espera e tenta outra vez.

**Arquivo `scripts/integracao.sh`**

```bash
#!/usr/bin/env bash
set -euo pipefail

# O SDK escreve na cópia. A pasta /fonte é somente para leitura.
work=$(mktemp -d)
pids=()
cleanup() {
    for pid in "${pids[@]}"; do kill "$pid" 2>/dev/null || true; done
    for pid in "${pids[@]}"; do wait "$pid" || true; done
    rm -r -- "$work"
}
trap cleanup EXIT
trap 'exit 130' INT TERM
cd /fonte
tar --exclude=bin --exclude=obj -cf - global.json dotnet-tools.json Circula.slnx \
    src tests scripts | tar -xf - -C "$work"
cd "$work"

READ_TOKEN=$(dotnet user-jwts create --project src/Circula.Api --name reader --audience circula-local --output token)
WRITE_TOKEN=$(dotnet user-jwts create --project src/Circula.Api --name librarian --role librarian --audience circula-local --output token)
export READ_TOKEN WRITE_TOKEN
dotnet tool restore
dotnet build Circula.slnx -warnaserror
dotnet test Circula.slnx --no-build
dotnet ef migrations has-pending-model-changes --project src/Circula.Infrastructure --startup-project src/Circula.Api --no-build
dotnet ef database update --project src/Circula.Infrastructure --startup-project src/Circula.Api --no-build

start() {
    local log="$work/$1.log" pid url i
    touch "$log"
    (
        cd src/Circula.Api
        exec dotnet bin/Debug/net10.0/Circula.Api.dll --urls http://127.0.0.1:0
    ) >"$log" 2>&1 &
    pid=$!
    pids+=("$pid")
    for ((i=0; i<240; i++)); do
        kill -0 "$pid" 2>/dev/null || break
        url=$(sed -n 's/.*Now listening on: \(http:\/\/127\.0\.0\.1:[0-9]*\).*/\1/p' "$log" | head -1)
        if [[ -n $url ]] && curl -fs --max-time 2 "$url/health/live" >/dev/null; then
            printf -v "$1" '%s' "$url"
            return
        fi
        sleep 0.25
    done
    echo "O servidor $1 não iniciou. Confira a configuração do capítulo 15." >&2
    return 1
}
start BASE
start SECOND_BASE
export BASE SECOND_BASE
for url in "$BASE" "$SECOND_BASE"; do
    anonymous=$(curl -sS --max-time 15 -o /dev/null -w '%{http_code}' "$url/openapi/v1.json")
    if [[ $anonymous != 401 ]]; then
        echo "OpenAPI sem credencial esperava HTTP 401, recebi $anonymous" >&2
        exit 1
    fi
    curl -fsS --max-time 15 -H "Authorization: Bearer $READ_TOKEN" "$url/openapi/v1.json" |
        jq -e '
            .components.securitySchemes.Bearer.scheme == "bearer"
            and (.paths["/books"].post.security | any(has("Bearer")))
            and (.paths["/books"].post.responses | has("401") and has("403"))
            and (.paths["/health/live"].get.security == null)
        ' > /dev/null
done
echo 'OK — contrato OpenAPI nas duas instâncias.'
bash scripts/smoke.sh
bash scripts/smoke.sh
for repetido in "$BASE" "$BASE/"; do
    if SECOND_BASE="$repetido" bash scripts/smoke.sh 2>"$work/guard"; then exit 1; fi
    grep -q 'endereços distintos' "$work/guard"
done
echo 'OK — duas rodadas e recusa de endereço duplicado.'
dotnet run --file scripts/Relogio.cs
```

Antes de iniciar o banco de teste, confira a sintaxe na raiz da solução. O comando usa uma sessão temporária de `dev` e também funciona se a bancada estiver parada.

```bash
# Máquina
docker compose run --rm -T --no-deps dev bash -n scripts/smoke.sh
docker compose run --rm -T --no-deps dev bash -n scripts/integracao.sh
```

O `-n` pede ao Bash que leia a sintaxe sem executar as instruções. Espere o código zero nos dois comandos. Se aparecer um erro em `status() {` ou `cleanup() {`, confira o final de linha no editor, salve em LF e repita antes de investigar a API.

**Máquina.** Execute o comando a partir da raiz. Use um nome de projeto livre, diferente do nome da bancada. Se estiver em outra sessão de estudo, troque `circula-ensaio` em todos os comandos deste capítulo. Basta o Docker da máquina. Nenhum serviço de teste precisa controlar o Docker.

```bash
# Máquina
docker compose -p circula-ensaio -f compose.test.yaml up --build --abort-on-container-exit --exit-code-from testes
echo $?
```

O [código de saída](https://docs.docker.com/reference/cli/docker/compose/up/) vem do serviço `testes`. Procure primeiro `OK — duas rodadas e recusa de endereço duplicado.` e depois `OK — PUT antecipado 409, repetição 204 e POST antecipado 409.` na saída. Confira o código `0`. Se a execução terminar com erro, localize a primeira falha nos logs antes de desmontar.

| Verificação | O que ela prova |
| --- | --- |
| `401` sem token e com token inválido, e `403` como leitor tentando escrever | As chamadas foram recusadas. Compare também o estado antes e depois da tentativa |
| `400` com título vazio e `404` para ID ausente | O contrato distingue validação de ausência |
| Conferir `Location`, limites de página e código do leitor | O cadastro indica onde ler o recurso e a API recusa entradas inválidas |
| Consultar o recibo existente sem token e o ausente com token | O primeiro pedido recebe 401. O segundo e a devolução do empréstimo inexistente recebem 404 |
| Enviar um título nulo, um com `\u0000` e outro com cem 📚 mais A | Os três recebem 400. O último título tem 201 unidades UTF-16 |
| Cadastrar cem 📚 e ler pelo outro processo | O POST recebe 201 e o GET devolve o título completo com 200 unidades UTF-16 |
| Pedir a retirada de um exemplar ausente com permissão | A API responde 404. Para um exemplar existente, tanto a retirada em aberto quanto o relógio atrasado podem produzir 409 |
| Tentar retirar e devolver como leitor, depois consultar o recibo | Após o PUT recusado o recibo continua aberto. O GET omite `memberCode` |
| Consultar o banco após a repetição e no fim | Os três códigos pertencem aos recibos certos e o total ativo muda de dois para zero |
| Criar no servidor A e ler no B | Os processos compartilham a base no teste |
| Receber `201` e `409` para o mesmo exemplar | Um pedido foi aceito e o outro recusado. Confira também o motivo e o estado dos recibos |
| Comparar o recibo antes e depois da primeira devolução | Ao retirar apenas `returnedAt` dos dois documentos, os dados restantes devem coincidir, inclusive a hora da retirada |
| Repetir a devolução antiga sem alterar a nova retirada | A operação usa a identidade do empréstimo e mantém o primeiro instante |

Em cada uma das duas chamadas em segundo plano, o shell guarda os cabeçalhos, o corpo e o código HTTP em arquivos separados. A opção `-D` do curl permite conferir o `Location` do vencedor.

O sufixo `%/` remove a barra final em cada endereço antes da comparação. Testamos tanto a repetição literal quanto a variante com uma barra. Essa comparação simples não identifica dois nomes diferentes para a mesma máquina. Aqui sabemos que há dois processos porque o roteiro iniciou ambos em portas distintas.

Na disputa, o script usa `wait` para esperar ambas antes de analisar o resultado. Testar a presença dos dois códigos permite que qualquer instância vença. Em seguida, o teste demonstra o efeito da disputa. O exemplar volta a aceitar um empréstimo quando o primeiro é devolvido, e repetir a devolução antiga não interfere com a nova retirada.

O teste passa mesmo se, em certa máquina, o escalonador despachar uma requisição imediatamente antes da outra. O roteiro de duas sessões do [capítulo 13](13%20-%20Transacoes%20e%20concorrencia.md) mostra a contenção de forma controlada e compara confirmação e rollback. O script protege o comportamento que o consumidor espera da API.

## Se falhar

Separe a saída de `banco-teste` da saída de `testes`. Num banco vazio, uma consulta a `__EFMigrationsHistory` pode chegar antes da criação da tabela. Confira se depois as duas migrations foram aplicadas. Durante a disputa, uma mensagem `duplicate key` no índice de empréstimos ativos pode ser justamente a segunda tentativa. Confira se a API converteu aquele conflito em `409` e se o roteiro chegou ao fim. Se faltar a confirmação seguinte, investigue o erro.

Se o Docker informar que esgotou as faixas de endereços (`address pools`) antes de criar a rede, nenhum teste começou. Cada projeto precisa de uma rede. Se você pode interromper a bancada de estudo desta pasta, encerre a API e saia das sessões de `dev`. Rode `./m down` na máquina, sem `--volumes`. Assim você libera a rede e mantém o banco. Repita o comando do ensaio. Se ainda faltar espaço, verifique com quem administra o Docker quais redes podem ser usadas. Preserve os projetos dos colegas.

Se aparecer `O servidor BASE não iniciou` ou a mesma mensagem para `SECOND_BASE`, a rodada parou antes da disputa. A função `start` guarda a saída em uma pasta temporária e a limpeza remove essa pasta. Para ver a causa, execute uma instância em primeiro plano na mesma configuração de teste, com o banco descartável. Use o mesmo nome de projeto que escolheu para o ensaio.

```bash
# Máquina
docker compose -p circula-ensaio -f compose.test.yaml run --rm -T testes bash -ec '
  pasta=$(mktemp -d)
  cp -R /fonte/src /fonte/global.json "$pasta/"
  cd "$pasta"
  dotnet run --project src/Circula.Api --no-launch-profile -- --urls http://127.0.0.1:0'
```

Procure a primeira exceção antes de `Now listening on`. Se o servidor iniciar, pare com Ctrl+C. Isso confere a partida do host. A emissão de tokens, as migrations e a disputa continuam a cargo do ensaio completo. Preserve os logs localmente e não compartilhe credenciais.

Se a chamada `offset=x` ou o JSON incompleto resultar em `500`, confira `ThrowOnBadRequest` no host do capítulo 14. Se obtiver `401` nas duas instâncias, confira a geração de tokens antes do build e o ambiente `Development`. Se só a escrita falhar com `403`, procure a role do segundo token. Se o servidor B devolver `404` para o exemplar criado em A, confirme a conexão com `banco-teste` em ambos.

Para experimentar uma regressão, pense no que aconteceria se o teste repetisse a devolução com `new_id` no lugar de `old_loan`. A chamada ainda poderia retornar `204`. É a consulta do recibo seguinte que revelaria o erro.

Remova os containers e a rede do ensaio. Se precisou desligar a bancada de estudo, rode `./m up` depois da limpeza abaixo. Em seguida, repita a seção “Consulta do catálogo de estudo” com o ID que guardou. Gere outro token local. Compare o título e o ID retornados com suas anotações. Os exemplares criados no ensaio não pertencem ao catálogo de estudo.

```bash
# Máquina
docker compose -p circula-ensaio -f compose.test.yaml down
```

## Um atalho que também encerra o ensaio

Se o teste falhar, o que deve acontecer com o banco temporário? Queremos liberar os recursos e devolver a falha a quem iniciou o ensaio. Na primeira rodada, fizemos isso em dois passos. Para rodadas independentes, podemos escolher um nome por execução. Veja a versão completa para uma nova rodada, em um terminal interativo.

```bash
# Máquina
docker compose -p "circula-ensaio-$$" -f compose.test.yaml up --build --abort-on-container-exit --exit-code-from testes
echo $?
docker compose -p "circula-ensaio-$$" -f compose.test.yaml down --rmi local
```

`$$` é o identificador do processo do shell. Use o mesmo terminal para as duas chamadas. `--exit-code-from testes` escolhe o resultado que interessa. Leia-o antes de `down`, pois `$?` muda a cada comando. `--rmi local` remove a imagem local gerada pelo Compose para o ensaio. A imagem nomeada do PostgreSQL permanece disponível.

Em `m`, encontre a linha `test)` do capítulo 7 e **troque essa linha inteira** pelo trecho abaixo. Se deixar o ramo antigo antes do novo, o primeiro já atenderá qualquer chamada a `test`.

**Substitua o ramo `test` de `m`**

```sh
    test)
        if [ "${1:-}" = integration ]; then
            shift
            sem_argumentos "$@"
            ensaio() {
                docker compose -p "circula-ensaio-$$" -f compose.test.yaml "$@"
            }
            encerrar() {
                resultado=$?
                limpeza=0
                ensaio down --rmi local || limpeza=$?
                if [ "$resultado" -ne 0 ]; then exit "$resultado"; fi
                exit "$limpeza"
            }
            trap encerrar 0
            ensaio up --build --abort-on-container-exit --exit-code-from testes
        else
            dev dotnet test Circula.slnx "$@"
        fi
        ;;
```

**Ajuda de `m`**

```text
  test integration        Testar a API com PostgreSQL descartável
```

O primeiro `shift` do arquivo consumiu `test`. Se a palavra seguinte for `integration`, o segundo `shift` a consome. A função `ensaio` fixa o arquivo e o nome para as duas operações. `trap` registra a limpeza na saída do script, inclusive quando `set -e` interrompe a execução por falha no teste. A primeira linha de `encerrar` guarda o código do ensaio antes de `down`. Imagine que o teste falhe com 37 e a limpeza com 11. A máquina recebe 37. Se o teste passar e só a limpeza falhar, recebe 11. O ramo `else` preserva os filtros do capítulo 7.

```bash
# Máquina
./m test integration
echo $?
```

Espere as duas disputas, a remoção dos containers e o código `0`. O ensaio pode rodar com a bancada desligada. Já `./m test` continua usando o SDK de `dev` e precisa da bancada ativa. Para investigar os containers depois de uma falha, escolha os comandos separados do início do capítulo e faça a limpeza após a inspeção.

## Uma falha por vez

Só comece depois que `./m test integration` terminar com código `0`. Escolha uma experiência. Antes de editar, preveja qual verificação vai falhar. Faça apenas a alteração indicada, rode `./m test integration` e confira a primeira falha e o código de saída com `echo $?`. Desfaça a alteração e rode de novo. Só passe à próxima experiência quando o código voltar a `0`. Assim uma falha no começo do script não esconde outra mais adiante.

### Dois códigos no mesmo pedido

Em `src/Circula.Api/Program.cs`, mude apenas `AllowDuplicateProperties` para `true`. Procure o primeiro desvio em `/loans`, com `201` no lugar de `400`. Restaure `false` e confira a recuperação.

### O endereço do recibo

Em `src/Circula.Api/Endpoints.cs`, troque `/loans/{loan.Id}` por `/loans/{loan.BookId}`. A disputa ainda produz 201 e 409, mas o endereço do vencedor contém o número do exemplar no lugar do recibo. Procure a falha em `Location`, restaure o endereço e repita.

### O exemplar verde

Em `scripts/smoke.sh`, na última comparação de `other_before`, passe `"$book"` em vez de `"$other_book"` para `receipt`. Preveja a primeira condição que falhará. Rode o ensaio. Depois restaure o argumento e repita.

**Diagnóstico.** O servidor ainda devolve um recibo com sucesso. Procure `Confira o recibo e o exemplar verde.` na saída de `testes`. A consulta encontra o identificador do verde, mas o campo `bookId` não aponta para o azul. Um teste que só lesse `returnedAt == null` aceitaria essa troca. Após restaurar o argumento, a tentativa adicional de retirar o azul deve continuar recebendo 409. Ela mede o que o próximo leitor consegue fazer.

### O relógio da API

Em `src/Circula.Api/Endpoints.cs`, no método `GiveBack`, troque só o status de `ReturnStatus.InvalidClock` de 409 para 400. Rode o ensaio. Os 17 testes de domínio e aplicação ainda passam, mas procure `PUT antecipado esperava 409` no fim da saída. Restaure 409 e repita. Esta diferença mostra por que testamos também a resposta HTTP.
