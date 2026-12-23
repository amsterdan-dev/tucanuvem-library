# 10. Uma suíte para os dois hosts

O cliente móvel vai trocar de servidor na terça-feira. No último ensaio, as duas versões devolveram `422` e apenas uma informou qual campo corrigir. Alguém anotou os status em uma planilha e declarou que a troca estava pronta.

Vamos escrever um teste capaz de discordar dessa conclusão. Ele só conhece HTTP. Se pedirmos que use o repositório do servidor para conferir o cadastro, deixaremos de testar a mesma superfície disponível ao cliente.

## Uma asserção que o terminal entende

Inicie uma das versões. Vamos separar o corpo, os cabeçalhos e o status, desta vez sem depender da leitura humana.

```bash
# dev B
base=http://127.0.0.1:5094
pasta=$(mktemp -d)
status=$(curl -sS --max-time 10 -D "$pasta/h" -o "$pasta/b" -w '%{http_code}' \
  -X POST "$base/chamados" --json '{"title":" ","priority":"alta"}')
test "$status" = 422 && jq -e '(.errors.title | length)>0 and (.errors.priority | length)>0' "$pasta/b"
echo $?
```

`-w` escreve o código depois da transferência. Como o corpo foi para um arquivo, a substituição `$(...)` guarda só o número. `--max-time` limita a espera. Em uma resposta como `422`, a transferência HTTP teve êxito e ainda queremos ler o erro de aplicação. Por isso esse helper não usa `curl -f`. A saída esperada é `true` e depois `0`.

## Lance pedidos contra qualquer uma das implementações

Crie `scripts` ao lado de `src`. A função `call` recebe status esperado, método, caminho e as demais opções do `curl`. Repare na separação entre a verificação do protocolo e as asserções do caso de uso. O roteiro cria e encerra seu próprio chamado. Use apenas as instâncias de estudo.

Antes de automatizar, escolha em que momento observar cada efeito. O próximo `curl` vai substituir os cabeçalhos e o corpo da resposta anterior. Guarde a marca do filtro na criação válida e compare com a do formulário recusado. Identifique também qual chamada exige uma leitura **antes** de o supervisor agir.

**Arquivo `scripts/http.sh`**

```bash
#!/usr/bin/env bash
set -euo pipefail
base=${1:?Informe a URL do servidor de teste}
dir=$(mktemp -d)
trap 'rm -r -- "$dir"' EXIT
body=$dir/body
headers=$dir/headers
call() {
    local want=$1 method=$2 path=$3 got
    shift 3
    : > "$body"
    got=$(curl -sS --max-time 10 -D "$headers" -o "$body" -w '%{http_code}' \
        -X "$method" "$base$path" "$@")
    if [[ $want != "$got" ]]; then
        echo "$method $path — esperava $want, recebi $got" >&2
        exit 1
    fi
}
field() {
    awk -v k="$1:" 'tolower($1)==k {sub(/\r$/, "", $2); print $2}' "$headers"
}
post='{"title":"Fila parada","priority":"normal"}'
call 201 POST /chamados --json "$post"
path=$(field location)
trace=$(field x-pauta-filtro)
case ${2:-} in
    minimal) test "$trace" = endpoint ;;
    mvc) test "$trace" = action ;;
    "") [[ $trace == endpoint || $trace == action ]] ;;
    *) echo "Informe minimal ou mvc." >&2; exit 2 ;;
esac
first_id=$(field x-pauta-id)
test -n "$first_id"
[[ $path == "/chamados/$(jq -er .id "$body")" ]]
call 200 GET "$path"
jq -e '.title=="Fila parada" and .closed==false' "$body" >/dev/null
call 400 POST /chamados --json '{"title":'
test -z "$(field x-pauta-filtro)"
bad_id=$(field x-pauta-id)
[[ -n $bad_id && $bad_id != "$first_id" ]]
call 415 POST /chamados -H 'Content-Type: text/plain' -d texto
call 422 POST /chamados --json '{"title":" ","priority":"alta"}'
test "$(field x-pauta-filtro)" = "$trace"
rejected_id=$(field x-pauta-id)
[[ -n $rejected_id && $rejected_id != "$first_id" && $rejected_id != "$bad_id" ]]
jq -e '
    def mensagens: type=="array" and length>0 and all(.[]; type=="string" and length>0);
    (.errors.title | mensagens) and (.errors.priority | mensagens)
' "$body" >/dev/null || {
    echo "422 incompleto. Confira errors.title e errors.priority." >&2
    exit 1
}
nul='{"title":"A\u0000B","priority":"normal"}'
call 422 POST /chamados --json "$nul"
jq -e '(.errors.title | length)>0 and (.errors | length == 1)' "$body" >/dev/null
call 500 GET /laboratorio/falha
failure_id=$(field x-pauta-id)
[[ -n $failure_id && $failure_id == "$(jq -er .requestId "$body")" ]]
call 404 GET /chamados/0
jq -e '.code=="chamado_ausente"' "$body" >/dev/null
call 200 GET "$path"
cp "$body" "$dir/open"
still_open() {
    call 200 GET "$path"
    cmp "$dir/open" "$body"
}
call 401 POST "$path/encerramento"
still_open
call 200 POST /laboratorio/sessoes/leitor
reader=$(jq -er .accessToken "$body")
call 403 POST "$path/encerramento" -H "Authorization: Bearer $reader"
still_open
call 200 POST /laboratorio/sessoes/supervisor
boss=$(jq -er .accessToken "$body")
call 204 POST "$path/encerramento" -H "Authorization: Bearer $boss"
call 200 GET "$path"
jq -e '.closed==true' "$body" >/dev/null
call 409 PUT "$path" --json "$post"
```

- `set -euo pipefail` ajuda a interromper o roteiro em falhas de comandos, variáveis ausentes e erros em um pipeline. `trap` remove a pasta criada por essa execução.
- A linha `: > "$body"` esvazia o arquivo. Se a próxima resposta não tiver conteúdo e o cliente não reescrever o arquivo, não queremos analisar o JSON do pedido anterior.
- `shift 3` consome os três parâmetros fixos. `"$@"` preserva o restante, inclusive um cabeçalho com espaços.
- Para cada campo recusado, exigimos pelo menos uma mensagem. No `jq`, um vetor vazio por si só não faz a verificação falhar. A função `mensagens` exige uma lista com pelo menos uma entrada e confere se cada entrada é uma string não vazia. Assim uma única string no lugar da lista também falha.
- O segundo argumento opcional identifica a variante. `contrato.sh` passa `minimal` ou `mvc` e exige o filtro correspondente. Sem esse argumento, o ensaio manual aceita qualquer uma das duas assinaturas. A resposta `500` também precisa trazer o mesmo identificador no cabeçalho e no corpo.
- O teste compara o ID com `Location` e usa o endereço retornado. Em seguida, confere título e estado. Depois de cada recusa de encerramento, `still_open` compara a ficha inteira com a cópia guardada. Isso protege contra uma falha discreta. Seria possível fechar o chamado e devolver 403. A consulta intermediária exige que ele continue aberto. A última leitura confere o efeito do pedido autorizado.

Rode a suíte contra a API que já está aberta.

```bash
# dev B
bash scripts/http.sh http://127.0.0.1:5094
echo $?
```

O resultado esperado é `0`. Para experimentar a outra implementação manualmente, troque A e repita o bloco. O servidor precisa estar em Development porque a suíte pede identidades locais no próprio container.

## Preserve um cliente de hoje

Uma equipe real nem sempre consegue atualizar o servidor e todos os clientes na mesma hora. Vamos guardar um consumidor pequeno que conhece apenas os campos usados hoje. Python já está na imagem. O cliente não instala pacotes.

**Arquivo `scripts/cliente.py`**

```python
import json
import sys
from urllib.request import urlopen

with urlopen(sys.argv[1] + "/chamados/42", timeout=5) as response:
    item = json.load(response)
assert item["id"] == 42 and isinstance(item["title"], str)
assert item["priority"] in ("normal", "urgente")
print(item["title"], item["priority"])
```

```bash
# dev B
python3 scripts/cliente.py http://127.0.0.1:5094
```

Ele consulta o chamado 42, lê o JSON e depende de três propriedades. No capítulo 15, vamos mantê-lo sem alteração. Se a API retirar um campo lido aqui, precisamos saber antes de oferecer uma nova versão.

## Retire o trabalho de alternar processos

Primeiro experimente uma partida independente, em outro Bash de `dev`. A porta zero pede uma porta livre ao sistema. `-o` mantém os binários dessa rodada separados dos artefatos da API aberta em A. `-warnaserror` transforma avisos de compilação em falhas.

```bash
# dev
dir=$(mktemp -d)
dotnet build src/Pauta.Api -warnaserror -o "$dir/app"
ConnectionStrings__Pauta='' ASPNETCORE_ENVIRONMENT=Development dotnet "$dir/app/Pauta.Api.dll" \
  --urls http://127.0.0.1:0 --Pauta:Host=mvc
```

Procure `Now listening on`. Teste o endereço informado em B e pare essa cópia com Ctrl+C. O roteiro a seguir faz essa descoberta sozinho. Ele espera apenas um intervalo limitado e grava os logs de partida em uma pasta privada da rodada.

Por que chamar `touch` antes de iniciar cada host? O shell pode chegar à leitura do endereço antes que o processo filho abra o arquivo de saída. Com o log já criado, o laço lê um arquivo vazio e tenta novamente até aparecer a porta.

**Arquivo `scripts/contrato.sh`**

```bash
#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."
dir=$(mktemp -d)
pid=
stop() {
    if [[ -n $pid ]]; then
        kill "$pid" 2>/dev/null || :
        wait "$pid" 2>/dev/null || :
        pid=
    fi
}
trap 'stop; rm -r -- "$dir"' EXIT
dotnet build src/Pauta.Api -warnaserror -o "$dir/app"
for host in minimal mvc; do
    echo "Testando $host"
    touch "$dir/$host.log"
    ConnectionStrings__Pauta='' ASPNETCORE_ENVIRONMENT=Development dotnet "$dir/app/Pauta.Api.dll" \
        --urls http://127.0.0.1:0 --Pauta:Host="$host" > "$dir/$host.log" 2>&1 &
    pid=$!
    base=
    for i in {1..250}; do
        base=$(sed -n 's/.*Now listening on: \(http:\/\/127\.0\.0\.1:[0-9]*\).*/\1/p' "$dir/$host.log")
        if [[ -n $base ]]; then break; fi
        sleep 0.1
    done
    [[ -n $base ]] || { cat "$dir/$host.log"; exit 1; }
    python3 scripts/cliente.py "$base"
    bash scripts/http.sh "$base" "$host"
    echo "OK — $host"
    stop
done
```

`$!` guarda o PID do servidor iniciado em segundo plano. A função `stop` encerra e espera esse processo. A cada volta, uma aplicação nova recebe outro armazenamento e os mesmos testes. Zeramos a configuração de conexão nessa execução para que o teste em memória continue isolado quando introduzirmos o banco no capítulo 16. O laço depende da mensagem de partida da configuração de log atual. Se você alterar o formato dos logs, reveja também como localiza a porta.

```bash
# dev B
bash scripts/contrato.sh
```

Na máquina, a forma completa é `docker compose exec dev bash scripts/contrato.sh`. Quando as duas variantes terminarem em `OK`, acrescente o ramo antes da ajuda de `m` e atualize a descrição antes de `HELP`.

**Acrescente em `m`**

```sh
    test)   sem_argumentos "$@"; dev bash scripts/contrato.sh ;;
```

**Ajuda de `m`**

```text
  test                  Testar as duas formas de expor a API
```

```bash
# Máquina
./m test
echo $?
```

Espere `OK — minimal`, `OK — mvc` e código `0`. A prova aqui é equivalência nas observações escolhidas. Ainda não medimos custo, persistência nem tráfego intenso.

## Exercício · Dê ao teste uma razão para falhar

Troque temporariamente `["errors"]` por `["campos"]` em `Rules.cs`. Preveja qual asserção deverá falhar. Rode a suíte e restaure o nome original. Repita a execução.

**Resposta comentada.** O status ainda é `422`. A expressão que procura as duas listas no corpo devolve falso. O código de saída de `jq -e` aciona o bloco depois de `||`. A mensagem indica quais campos conferir, sem despejar os dados das chamadas. Restaure `errors` e procure os dois resultados de sucesso. A falha aparece mesmo se a mesma alteração quebrar os dois servidores de forma idêntica. Comparar apenas uma resposta com a outra não detectaria uma regressão comum às duas.

**A seguir** · [Uma lista que muda durante a leitura](11%20-%20Uma%20lista%20que%20muda%20durante%20a%20leitura.md)
