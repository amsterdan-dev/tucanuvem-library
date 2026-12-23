# 14. Dois programas no mesmo estoque

Às nove da manhã, Lia já conferiu uma prateleira. O restante do depósito ainda está sem localização. Mauro quer converter os nulos em `PENDENTE` para que o estado fique explícito. O terminal do balcão antigo continua aceitando cadastros.

**Como você reconheceria o fim do trabalho?** Um lote que altera zero linhas pode significar que acabou. Pode também significar que todas as linhas que faltam estão ocupadas.

## Trabalhe em lotes que possam ser repetidos

Vamos começar com algumas peças fictícias. A cláusula de conflito permite repetir a preparação sem sobrescrever cadastros existentes.

```bash
# Máquina
./m sql -c "INSERT INTO parts(code,balance)
SELECT 'LOTE-'||n,1 FROM generate_series(1,12) s(n)
ON CONFLICT(code) DO NOTHING;"
./m sql -c "SELECT count(*) AS faltam FROM parts WHERE shelf IS NULL;"
```

Anote quantas faltam. A resposta depende das experiências anteriores. Agora escolha um limite pequeno o suficiente para conseguirmos ver várias iterações.

**Arquivo `src/Estoque/Backfill.cs`**

```csharp
using Microsoft.EntityFrameworkCore;

static class Backfill
{
    public static async Task Run(string connection)
    {
        var options = new DbContextOptionsBuilder<Inventory>().UseNpgsql(connection).Options;
        await using var db = new Inventory(options);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(60));
        const int size = 5;
        const string pending = "PENDENTE";
        int total = 0;
        while (true)
        {
            var changed = await db.Database.ExecuteSqlAsync($"""
                WITH batch AS (
                    SELECT id FROM parts WHERE shelf IS NULL
                    ORDER BY id LIMIT {size} FOR UPDATE SKIP LOCKED
                )
                UPDATE parts AS p SET shelf = {pending}
                FROM batch AS b WHERE p.id = b.id AND p.shelf IS NULL
                """, timeout.Token);
            if (changed == 0) break;
            Console.WriteLine($"Lote={changed}");
            total += changed;
        }
        var remaining = await db.Database.SqlQuery<int>($"""
            SELECT count(*)::integer AS "Value" FROM parts WHERE shelf IS NULL
            """).SingleAsync(timeout.Token);
        Console.WriteLine($"Preenchidas={total} pendentes de conversão={remaining}");
        if (remaining != 0)
            throw new Exception("Ainda há valores nulos. Confira bloqueios e repita.");
    }
}
```

Leia o comando de dentro para fora. A expressão `batch` escolhe até cinco identificadores em ordem. `FOR UPDATE` reserva as linhas selecionadas para a alteração. `SKIP LOCKED` permite que o comando pule uma linha já bloqueada por outro escritor. A [descrição de bloqueios em SELECT](https://www.postgresql.org/docs/18/sql-select.html#SQL-FOR-UPDATE-SHARE) explica por que essa visão incompleta serve para dividir trabalho e seria perigosa para fechar o saldo de um inventário.

A seleção e a escrita fazem parte de uma única instrução. O `UPDATE` associa a chave e repete a condição de nulo. Nenhuma etiqueta já preenchida faz parte da tarefa. Sem uma transação externa, cada comando bem-sucedido confirma o seu lote. Se o processo cair depois do segundo, a próxima execução recomeça pelos nulos restantes. Envolver o laço inteiro em uma transação longa mudaria esse comportamento e prolongaria a retenção dos bloqueios.

O SQL foi escolhido para expressar diretamente a seleção com bloqueio. `ExecuteSqlAsync` recebe aqui uma cadeia interpolada que mantém os valores como parâmetros. Identificadores e palavras da consulta são fixos. Não monte uma string com entrada do usuário para depois passá-la como SQL bruto. A [documentação de consultas SQL do EF](https://learn.microsoft.com/en-us/ef/core/querying/sql-queries) também explica o apelido `"Value"` usado para compor sobre um resultado escalar.

**Em `src/Estoque/Program.cs`, substitua**

```csharp
app.MapLocation();
app.Run();
```

**Por**

```csharp
app.MapLocation();
if (app.Environment.IsDevelopment() && app.Configuration["Experimento"] == "preencher")
{
    await Backfill.Run(connection);
    return;
}
app.Run();
```

```bash
# Máquina
docker compose exec dev dotnet run --project src/Estoque --no-launch-profile -- --Experimento=preencher
docker compose exec dev dotnet run --project src/Estoque --no-launch-profile -- --Experimento=preencher
```

Aqui repetimos de propósito. Em uma execução encontramos 26 linhas, cinco lotes de cinco e um de uma. Na segunda, zero escritas. Compare com sua própria contagem. O número de pendências de conversão deve ser zero nas duas saídas bem-sucedidas. As peças marcadas como `PENDENTE` ainda precisam de conferência física.

## Ponha as duas versões na mesma sala

É fácil provar que a nova versão lê os próprios dados. A parte interessante é receber uma peça do programa antigo, mudar a prateleira pelo novo e registrar a saída pelo antigo. Vamos ainda simular a repetição do pedido na versão nova.

Cada versão recebe um arquivo de log antes de iniciar. O comando `touch` cria o arquivo vazio. Se deixarmos essa tarefa para o processo em segundo plano, o leitor da porta pode tentar abrir o arquivo antes de ele existir. Enquanto o log está vazio, a espera continua.

**Arquivo `scripts/convivencia.sh`**

```bash
#!/usr/bin/env bash
set -euo pipefail
old=${1:-.anterior/Estoque.dll}
test -f "$old" || { echo "Recupere a versão 12 antes do ensaio." >&2; exit 1; }
tmp=$(mktemp -d)
pids=()
finish() {
    for p in "${pids[@]}"; do kill "$p" 2>/dev/null || :; wait "$p" || :; done
    rm -r -- "$tmp"
}
trap finish EXIT
dotnet build src/Estoque -warnaserror -o "$tmp/atual"
start() {
    touch "$tmp/$2.log"
    dotnet "$1" --urls http://127.0.0.1:0 > "$tmp/$2.log" 2>&1 &
    local pid=$!
    pids+=("$pid")
    for i in {1..250}; do
        url=$(sed -n 's/.*Now listening on: \(http:\/\/127\.0\.0\.1:[0-9]*\).*/\1/p' "$tmp/$2.log")
        if [[ -n $url ]]; then return; fi
        if ! kill -0 "$pid" 2>/dev/null; then
            echo "A API $2 encerrou antes de anunciar a porta." >&2
            sed -nE 's/^Unhandled exception[.] ([[:alnum:]_.]+Exception):.*/Tipo de erro: \1/p' "$tmp/$2.log" >&2
            exit 1
        fi
        sleep 0.1
    done
    echo "A API $2 não anunciou a porta no tempo esperado." >&2
    exit 1
}
start "$old" anterior
a=$url
start "$tmp/atual/Estoque.dll" atual
b=$url
test "$a" != "$b"

code=$(cat /proc/sys/kernel/random/uuid)
input=$(jq -nc --arg code "$code" '{code:$code,balance:2}')
id=$(curl -fsS "$a/pecas" --json "$input" | jq -er .id)
status=$(curl -sS -o /dev/null -w '%{http_code}' "$a/pecas/$id/local")
if [[ $status != 404 ]]; then
    echo "A versão 12 deveria devolver 404 em /local, recebi $status. Confira .anterior." >&2
    exit 1
fi
locality="$b/pecas/$id/local"
curl -fsS "$locality" | jq -e '.label=="PENDENTE"' >/dev/null
test "$(curl -sS -o /dev/null -w '%{http_code}' -X PUT "$locality" --json '{"label":"B-09"}')" = 204
op=$(cat /proc/sys/kernel/random/uuid)
order=$(jq -nc --arg k "$op" '{operation:$k,quantity:1}')
receipt() {
    local status
    status=$(curl -sS --max-time 15 -o "$tmp/$2" -w '%{http_code}' "$1/pecas/$id/pedidos" --json "$order")
    if [[ $status != 200 ]]; then
        echo "$2 recebeu $status em /pedidos, esperava 200." >&2
        exit 1
    fi
    jq -es --arg k "$op" --argjson i "$id" \
        'length==1 and .[0].operation==$k and .[0].partId==$i and .[0].quantity==1' \
        "$tmp/$2" >/dev/null || {
        echo "Comprovante ausente ou divergente em $2." >&2
        exit 1
    }
}
verify() {
    for api in "$a" "$b"; do
        curl -fsS "$api/pecas/$id" | jq -e '.balance==1' >/dev/null || {
            echo "Saldo incorreto após $1." >&2
            exit 1
        }
        curl -fsS "$api/pecas/$id/historico" | jq -e --arg k "$op" \
            'has("next") and .next==null and (.items|length)==1 and
             .items[0].operation==$k and .items[0].quantity==1' >/dev/null || {
            echo "Histórico incorreto após $1." >&2
            exit 1
        }
    done
}
receipt "$a" recibo
verify "a primeira saída"
receipt "$b" repetido
verify "a repetição"
cmp "$tmp/recibo" "$tmp/repetido"
curl -fsS "$locality" | jq -e '.label=="B-09"' >/dev/null
echo "OK — duas versões, peça $id, saldo 1 e local B-09"
```

Se um processo terminar antes de anunciar a porta, o roteiro identifica qual versão parou e procura o tipo da exceção no log, sem exibir a mensagem completa. Confira se a configuração de conexão existe e se o executável antigo foi publicado. Se o processo estiver vivo ao fim da espera, confira a demora na partida e o formato da linha `Now listening on`.

O script compila a versão atual em uma pasta temporária. O primeiro processo usa a saída congelada no capítulo 12. Cada processo pede ao sistema uma porta livre no loopback do próprio container. O cliente lê as portas dos logs de inicialização. A lista de processos permite encerrá-los quando o ensaio terminar, inclusive em caso de erro.

```bash
# Máquina
docker compose exec dev bash scripts/convivencia.sh
```

Confira o saldo e o extrato nas duas APIs **antes** de reapresentar a operação. Se a antiga entregasse um recibo sem gravar nada, a nova poderia fazer a primeira retirada e o saldo final sozinho esconderia a falha. Repita a leitura depois da segunda via para descartar outra baixa.

Para cada pedido verificamos o status 200, a operação, a peça e a quantidade. A opção `-s` do `jq` reúne os documentos em uma lista. Um corpo vazio gera uma lista vazia e falha no teste de tamanho. Comparar os arquivos com `cmp` sozinho aceitaria dois arquivos vazios.

O `404` no recurso de localização do primeiro processo é uma prova importante. Se tivéssemos sobrescrito a versão antiga com a nova, as duas responderiam à rota e o ensaio pararia. O resultado esperado é uma peça de saldo um em ambas, recibos iguais e etiqueta `B-09` preservada após a baixa.

## Guarde os dois comandos separadamente

Preencher dados pendentes e exercitar duas versões têm efeitos diferentes. O segundo cria uma peça de teste e consome uma unidade a cada execução. O primeiro atua sobre **todas** as linhas sem etiqueta da bancada. Para a prova com base nova, incluiremos o preenchimento. Com o esquema final do capítulo 15, essa base já nasce sem linhas nulas. O sucesso de `./m test` no projeto pronto não demonstra a conversão de registros antigos. Faça a experiência dos lotes e da linha bloqueada nesta etapa, antes de tornar a coluna obrigatória. A convivência depende da versão anterior que só o percurso entre capítulos produz.

**Em `m`, substitua**

```sh
    isolate) fixed "$@"; compose_exec dev dotnet run --project src/Estoque --no-launch-profile -- --Experimento=isolamento ;;
    help|-h|--help)
```

**Por**

```sh
    isolate) fixed "$@"; compose_exec dev dotnet run --project src/Estoque --no-launch-profile -- --Experimento=isolamento ;;
    fill) fixed "$@"; compose_exec dev dotnet run --project src/Estoque --no-launch-profile -- --Experimento=preencher ;;
    coexist) fixed "$@"; compose_exec dev bash scripts/convivencia.sh ;;
    help|-h|--help)
```

**Em `m`, substitua**

```sh
  isolate             Observar leituras e repetir a transação
HELP
```

**Por**

```sh
  isolate             Observar leituras e repetir a transação
  fill                Preencher locais nulos em lotes
  coexist             Confrontar a API anterior e a atual
HELP
```

**Em `scripts/preparar.sh`, substitua**

```bash
dotnet run --project src/Estoque --no-build --no-launch-profile -- --Experimento=isolamento
```

**Por**

```bash
dotnet run --project src/Estoque --no-build --no-launch-profile -- --Experimento=isolamento
dotnet run --project src/Estoque --no-build --no-launch-profile -- --Experimento=preencher
```

```bash
# Máquina
./m fill
./m coexist
./m sql -c "SELECT code,shelf FROM parts WHERE shelf='B-09' ORDER BY id DESC LIMIT 2;"
```

## Exercício · O lote vazio que falhou

Abra dois terminais. Em A, inicie `./m sql`. Prepare uma nova peça, abra uma transação e retenha apenas essa linha. Espere no prompt após o `SELECT`.

```sql
-- psql em A
INSERT INTO parts(code,balance) VALUES ('OCUPADA',1) ON CONFLICT(code) DO NOTHING;
BEGIN;
SELECT id FROM parts WHERE code='OCUPADA' FOR UPDATE;
```

Em B rode `./m fill`. Depois execute `ROLLBACK;` em A e saia com `\q`. Repita `./m fill` em B. Para refazer o exercício escolha um código novo nas duas instruções.

**Resposta comentada.** O cadastro foi confirmado antes do `BEGIN`. A primeira execução pula a linha ocupada, mas a consulta de contagem ainda enxerga o nulo. O programa termina com erro e uma pendência. Depois da liberação, a segunda execução alcança a peça. Mesmo uma contagem zero descreve um instante. O programa antigo pode inserir outra peça sem etiqueta um segundo depois. A última etapa da migração precisa cuidar desse intervalo.

**A seguir** · [Quando o campo passa a ser obrigatório](15%20-%20Quando%20o%20campo%20passa%20a%20ser%20obrigat%C3%B3rio.md)
