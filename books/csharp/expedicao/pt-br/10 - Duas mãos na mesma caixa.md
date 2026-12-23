# 10. Duas mãos na mesma caixa

Bia e Caio apertam o botão quase juntos. Se cada processo usar seu próprio `lock`, os dois podem observar um depósito vazio. Desenhe duas colunas e escreva **consultar, decidir, gravar** em cada uma. Você consegue colocar as duas consultas antes da primeira gravação?

Vamos mudar quem arbitra a disputa. A chave da tentativa passa a ser única para todos os clientes **desse banco**. Cada ensaio começa com um banco novo. O perfil padrão da bancada continua em memória para preservar o ciclo curto dos primeiros capítulos.

## Faça uma mudança pequena no banco

**Arquivo `sql/001-up.sql`**

```sql
BEGIN;
CREATE TABLE labels (
    request uuid PRIMARY KEY,
    shipment uuid NOT NULL,
    grams integer NOT NULL CHECK (grams BETWEEN 1 AND 30000),
    number integer GENERATED ALWAYS AS IDENTITY UNIQUE
);
COMMIT;
```

Esta é a primeira migração. A transação protege a criação do esquema. A chave primária impede duas linhas para a mesma solicitação. O intervalo de peso tem uma segunda finalidade. Mesmo um importador que ignore a API encontra uma restrição no armazenamento.

**Em `src/Shipping/Shipping.csproj`, substitua**

```xml
    <PackageReference Include="Microsoft.AspNetCore.OpenApi" Version="10.0.16" />
  </ItemGroup>
```

**Por**

```xml
    <PackageReference Include="Microsoft.AspNetCore.OpenApi" Version="10.0.16" />
    <PackageReference Include="Npgsql" Version="10.0.4" />
  </ItemGroup>
```

**Arquivo `src/Shipping/PgCarrier.cs`**

```csharp
using Npgsql;

namespace Shipping;

public sealed class PgCarrier(NpgsqlDataSource db) : ICarrier
{
    public Label Issue(Guid key, Parcel parcel)
    {
        using var cmd = db.CreateCommand("""
            INSERT INTO labels AS l (request, shipment, grams) VALUES ($1, $2, $3)
            ON CONFLICT (request) DO UPDATE SET request = excluded.request
            WHERE l.shipment = excluded.shipment AND l.grams = excluded.grams
            RETURNING number
            """);
        cmd.Parameters.AddWithValue(key);
        cmd.Parameters.AddWithValue(parcel.Shipment);
        cmd.Parameters.AddWithValue(parcel.Grams);
        if (cmd.ExecuteScalar() is not int number) throw new KeyConflict();
        return new Label(parcel.Shipment, parcel.Grams, number);
    }
}
```

`$1`, `$2` e `$3` são parâmetros posicionais do [Npgsql](https://www.npgsql.org/doc/basic-usage.html). O banco recebe a instrução e os valores separadamente. Reutilizamos uma fonte de dados que gerencia o conjunto de conexões. Cada chamada cria e descarta seu próprio comando.

Leia o [ON CONFLICT do PostgreSQL](https://www.postgresql.org/docs/18/sql-insert.html) para os três pedidos. Um novo insere e recebe o número. Um igual atualiza a chave para o próprio valor e recupera o número já emitido. Um divergente encontra a chave, falha no `WHERE` e não devolve linha. Esse é o sinal para `KeyConflict`. O segundo caminho também escreve uma versão da linha e pode disparar gatilhos de atualização. Meça esse custo antes de usar a técnica numa tabela muito disputada.

**Em `src/Shipping/Program.cs`, substitua**

```csharp
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton<ICarrier, Depot>();
builder.Services.AddScoped<Desk>();
builder.Services.AddSingleton(TimeProvider.System);
```

**Por**

```csharp
var builder = WebApplication.CreateBuilder(args);
if (builder.Configuration.GetConnectionString("Depot") is { } dsn)
{
    builder.Services.AddSingleton(_ => Npgsql.NpgsqlDataSource.Create(dsn));
    builder.Services.AddSingleton<ICarrier, PgCarrier>();
}
else builder.Services.AddSingleton<ICarrier, Depot>();
builder.Services.AddScoped<Desk>();
builder.Services.AddSingleton(TimeProvider.System);
```

## Solte os dois clientes juntos

A barreira espera os dois trabalhadores chegarem antes de liberar as chamadas. Use uma chave nova por corrida e compartilhe o mesmo pedido dentro do par. `result()` faz uma exceção no trabalhador chegar ao processo que decide a aprovação.

**Arquivo `scripts/race.py`**

```python
from concurrent.futures import ThreadPoolExecutor
from threading import Barrier
from urllib.request import Request, urlopen
import json
import uuid

gate = Barrier(2, timeout=10)
parcel = dict(shipment=str(uuid.uuid4()), grams=750)


def send(parcel, wait=False):
    req = Request("http://api:8080/etiquetas", json.dumps(parcel).encode(),
                  {"Content-Type": "application/json"})
    if wait:
        gate.wait()
    with urlopen(req, timeout=10) as response:
        label = json.load(response)
    if (type(label["number"]) is not int or label["number"] <= 0
            or label != dict(parcel, number=label["number"])):
        raise ValueError(label)
    return label["number"]


with ThreadPoolExecutor(2) as pool:
    a, b = [pool.submit(send, parcel, True) for _ in range(2)]
    numbers = [a.result(), b.result()]
    if numbers[0] != numbers[1]:
        raise ValueError(numbers)

other = dict(shipment=str(uuid.uuid4()), grams=750)
another = send(other)
if another == numbers[0]:
    raise ValueError("Duas remessas diferentes receberam a mesma etiqueta.")
for item, number in sorted([(parcel["shipment"], numbers[0]), (other["shipment"], another)]):
    print(item, item, 750, number, sep="|")
```

**Qual linha pertence à caixa?** Envie uma terceira solicitação depois da disputa. A caixa tem os mesmos 750 g e outro código. Se procurássemos somente pelo peso, poderíamos entregar a etiqueta da vizinha. O cliente imprime duas linhas ordenadas por remessa. Cada uma contém a chave da operação, o código da remessa, o peso e o número recebido. Neste serviço a chave é o código da própria remessa, por isso ele aparece duas vezes. O teste vai comparar as duas linhas com a saída do banco, campo por campo.

A barreira aproxima as partidas. O escalonador ainda pode serializar a chegada ao banco. A restrição vale mesmo nessa situação. Para investigar uma espera por bloqueio, abra duas sessões e mantenha a transação da primeira aberta até observar a segunda esperando.

## Defina o dono da infraestrutura

**Arquivo `compose.lab.yaml`**

```yaml
services:
  db:
    image: postgres:18.7-alpine
    environment:
      POSTGRES_PASSWORD: ${LAB_PASSWORD:?Use o laboratório}
    healthcheck:
      test: ["CMD", "pg_isready", "-h", "127.0.0.1", "-U", "postgres"]
      interval: 1s
      timeout: 2s
      retries: 60
  api:
    build: .
    environment:
      ASPNETCORE_HTTP_PORTS: 8080
      ConnectionStrings__Depot: Host=db;Database=postgres;Username=postgres;Password=${LAB_PASSWORD}
  client:
    build: ./dev
    volumes:
      - ./scripts:/proof:ro
```

A configuração fica em um arquivo separado, sem portas publicadas. A senha é descartável. O administrador local existe só nesta rede efêmera. Não copie essas permissões para a aplicação de uma empresa. Aqui escolhemos o Compose para controlar a vida do banco com Docker no computador. [Testcontainers para .NET](https://dotnet.testcontainers.org/dind/) permite pôr esse controle em uma fixture. Rodar a fixture dentro de `dev` exigiria também prover acesso a um daemon Docker. Mantemos esse acesso fora da bancada.

O script do banco roda no Bash da máquina para controlar o Compose. As chamadas a Python, psql, curl e jq acontecem nos serviços. O `cat` no container lê um identificador aleatório do Linux para criar a senha sem gravar um arquivo. A pasta `scripts` entra em `/proof` somente para leitura. Evite imprimir a configuração expandida do Compose com a senha.

Veja os comandos de uma partida em uma subshell. `-p` escolhe o projeto isolado, `--wait` aguarda a verificação de saúde e `-T` deixa o SQL entrar pela entrada padrão. Use um identificador novo por ensaio e preserve-o para todos os comandos dessa rodada. O UUID do projeto é independente da senha do banco.

```bash
# Máquina
(
  set -eu
  export LAB_PASSWORD=$(docker run --rm --entrypoint cat postgres:18.7-alpine /proc/sys/kernel/random/uuid)
  trial_id=$(docker run --rm --entrypoint cat mcr.microsoft.com/dotnet/sdk:10.0.405 /proc/sys/kernel/random/uuid)
  project="exp-aula-${trial_id:?}"
  echo "Ensaio $project" >&2
  dc() { docker compose -p "$project" -f compose.lab.yaml "$@"; }
  trap 'dc down --volumes --rmi local' EXIT
  dc up -d --wait db
  dc exec -T db psql -X -v ON_ERROR_STOP=1 -U postgres < sql/001-up.sql
  dc up -d --build api
  dc run --rm --build -T client bash /proof/rede.sh http://api:8080
  dc run --rm -T client python3 /proof/race.py
  dc exec -T db psql -X -U postgres -c 'SELECT grams, number FROM labels'
)
```

## Verifique a recusa e a limpeza

O script acrescenta uma inserção válida dentro de uma transação, tenta inserir peso zero e exige especificamente uma violação de `CHECK`. Se o banco aceitar zero, a exceção que levantamos tem outro tipo e encerra a prova. Após `ROLLBACK` a contagem deve voltar a zero. As chamadas HTTP usam outras conexões e confirmam suas próprias gravações. O descarte final da infraestrutura isola essas gravações entre execuções.

**Arquivo `scripts/db.sh`**

```bash
#!/usr/bin/env bash
set -euo pipefail
export LAB_PASSWORD=$(docker run --rm --entrypoint cat postgres:18.7-alpine /proc/sys/kernel/random/uuid)
test -n "$LAB_PASSWORD"
trial_id=$(docker run --rm --entrypoint cat mcr.microsoft.com/dotnet/sdk:10.0.405 /proc/sys/kernel/random/uuid)
project="exp-db-${trial_id:?}"
echo "Ensaio $project" >&2
dc() { docker compose -p "$project" -f compose.lab.yaml "$@"; }
sql() { dc exec -T db psql -X -qAt -v ON_ERROR_STOP=1 -U postgres "$@"; }
trap 'dc down --volumes --rmi local' EXIT
dc up -d --wait db
sql < sql/001-up.sql

sql <<'SQL'
BEGIN;
INSERT INTO labels (request, shipment, grams) VALUES (gen_random_uuid(), gen_random_uuid(), 1);
DO $$
BEGIN
    BEGIN
        INSERT INTO labels (request, shipment, grams) VALUES (gen_random_uuid(), gen_random_uuid(), 0);
        RAISE EXCEPTION 'Peso zero passou';
    EXCEPTION WHEN check_violation THEN
        NULL;
    END;
END $$;
ROLLBACK;
SQL
test "$(sql -c 'SELECT count(*) FROM labels')" = 0
dc up -d --build api
dc run --rm --build -T client bash /proof/rede.sh http://api:8080
test "$(sql -c 'SELECT count(*) FROM labels WHERE grams=501')" = 1

seen=$(dc run --rm -T client python3 /proof/race.py)
stored=$(sql -c 'SELECT request,shipment,grams,number FROM labels WHERE grams=750 ORDER BY shipment')
if [[ -z $seen || $seen != "$stored" ]]; then
    echo 'A etiqueta impressa diverge da linha persistida.' >&2
    exit 1
fi
test "$(sql -c 'SELECT count(*) FROM labels')" = 3
echo 'OK — restrição, rollback e concorrência'
```

```bash
# Máquina
bash scripts/db.sh
```

O novo ramo de `m` usa o Bash do computador. Tanto o comando completo quanto `./m db` iniciam e encerram seu próprio laboratório. Se repetir a prova, o banco anterior já terá sido descartado.

**Em `m`, substitua**

```bash
    contract) fixed "$@"; dev bash scripts/contract.sh ;;
    help|-h|--help)
```

**Por**

```bash
    contract) fixed "$@"; dev bash scripts/contract.sh ;;
    db) fixed "$@"; bash scripts/db.sh ;;
    help|-h|--help)
```

**Em `m`, substitua**

```bash
  contract            Comparar OpenAPI e verificar o pacto local
HELP
```

**Por**

```bash
  contract            Comparar OpenAPI e verificar o pacto local
  db                  Ensaiar persistência e concorrência
HELP
```

```bash
# Máquina
./m db
```

## Exercício · Onde foram parar os números

Imagine que os dois clientes da barreira receberam a etiqueta 6. Na tabela há três linhas, uma de 501 g e duas de 750 g. Isso significa que perdemos etiquetas?

**Resposta comentada.** A [sequência de identidade](https://www.postgresql.org/docs/18/functions-sequence.html) pode avançar até em uma transação desfeita ou em uma tentativa que encontra conflito. Conte efeitos por remessa e compare os números recebidos. Fixar o próximo número no teste misturaria a política da sequência com a promessa feita a Bia.

## O mesmo número em dois lugares

Duas respostas trouxeram o mesmo número positivo. O banco contém duas linhas com esse peso. Como provar que essa linha pertence às duas chamadas?

**Resposta comentada.** Guarde o identificador enviado pelos dois clientes. Compare a remessa, o número e o peso de cada resposta com a linha persistida para aquela chave. Só contar linhas com 750 g não permite separar duas caixas desse peso num banco reutilizado. Na função `send`, experimente devolver `label["number"] + 1`. Os dois clientes ainda vão concordar entre si. Rode a prova e espere a mensagem que compara etiqueta e linha persistida. Restaure a função e repita com um banco novo.

**A seguir** · [A confirmação que ficou do outro lado](11%20-%20A%20confirma%C3%A7%C3%A3o%20que%20ficou%20do%20outro%20lado.md)
