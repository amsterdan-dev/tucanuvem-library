# 7. Uma prova em banco vazio

Uma colega recebe o projeto, inicia o banco e tenta cadastrar a primeira peça. A aplicação responde que a relação `parts` não existe. No computador de quem escreveu o código, tudo continua funcionando.

**Antes de corrigir**, escolha uma hipótese. Faltou um arquivo de migration no projeto? A imagem contém um binário antigo? Alguém aplicou uma mudança manual só na base de desenvolvimento? O volume que conservou nossos cadastros pode conservar também uma dependência escondida.

Vamos criar outra rede com outra senha e dois volumes novos. O banco de estudo poderá permanecer ligado. A prova vai terminar com a remoção apenas dos recursos do ensaio.

## Defina o que precisa sobreviver à construção

Se este terminal está em uma bancada recém-iniciada com `./m up`, rode primeiro `./m dotnet tool restore` e `./m dotnet restore src/Estoque`.

```bash
# Máquina
./m ef migrations list
./m ef migrations has-pending-model-changes
```

Procure as migrations Inicial, Historico e Versao. Confira os três pares de arquivos e `InventoryModelSnapshot.cs` em `src/Estoque/Migrations`.

A construção da imagem começa na raiz e envia ao Docker apenas os insumos necessários. O primeiro Dockerfile, na pasta `dev`, continua sendo usado para desenvolver.

**Arquivo `.dockerignore`**

```text
**
!global.json
!src/Estoque/*.cs
!src/Estoque/*.csproj
!src/Estoque/Migrations/*.cs
```

**Arquivo `Dockerfile`**

```dockerfile
FROM mcr.microsoft.com/dotnet/sdk:10.0.405 AS build
WORKDIR /work
COPY global.json .
COPY src/Estoque/*.csproj src/Estoque/
RUN dotnet restore src/Estoque
COPY src/Estoque/*.cs src/Estoque/
COPY src/Estoque/Migrations/*.cs src/Estoque/Migrations/
RUN dotnet publish src/Estoque -c Release --no-restore -o /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0.16
WORKDIR /app
COPY --from=build /app .
USER $APP_UID
ENTRYPOINT ["dotnet", "Estoque.dll"]
```

Há uma armadilha aqui. Se copiar toda a pasta de desenvolvimento, você pode sobrescrever o arquivo de dependências que o SDK acabou de gerar com outro que aponta para o cache do container de estudo. O sintoma é um build que funciona no diretório novo e falha depois da primeira compilação local. Selecionamos os fontes e as migrations explicitamente e deixamos `bin` e `obj` de fora.

A etapa de compilação copia primeiro o projeto para que uma alteração apenas nos fontes possa aproveitar a restauração de pacotes anterior. `dotnet publish` prepara a saída Release. O comando `--no-restore` é adequado porque acabamos de restaurar esse mesmo projeto. A etapa final recebe a saída e executa com o usuário sem privilégios fornecido pela imagem ASP.NET.

O banco é atualizado por um processo que dispõe do SDK antes da partida da API. O binário de execução não cria tabelas ao receber o primeiro pedido. Esse limite permite inspecionar uma alteração antes de colocá-la em uso.

## Acrescente o serviço de execução só no ensaio

**Arquivo `compose.prova.yaml`**

```yaml
services:
  api:
    build: .
    environment:
      ASPNETCORE_ENVIRONMENT: Production
      ASPNETCORE_HTTP_PORTS: 8080
      ConnectionStrings__Estoque: Host=db;Database=estoque;Username=estoque;Password=${ALMOX_PASSWORD:?Gere uma senha}
    depends_on:
      db:
        condition: service_healthy
```

O primeiro arquivo Compose fornece `db`, `dev` e os volumes. O segundo acrescenta `api`. O cliente que roda em `dev` chama `http://api:8080` pela rede interna. Não publicamos uma segunda porta HTTP. A configuração `Production` desliga os modos de experimento da aplicação nesse processo. Todo o ensaio continua local.

## Prepare o banco com os arquivos que sua colega receberia

**Arquivo `scripts/preparar.sh`**

```bash
#!/usr/bin/env bash
set -euo pipefail
tmp=$(mktemp -d)
trap 'rm -r -- "$tmp"' EXIT
mkdir -p "$tmp/src/Estoque"
cp -R global.json .config "$tmp"
cp -R src/Estoque/{*.cs,*.csproj,Migrations} "$tmp/src/Estoque"
cd "$tmp"
dotnet tool restore
dotnet build src/Estoque -warnaserror
dotnet ef migrations has-pending-model-changes --project src/Estoque --no-build
dotnet ef database update --project src/Estoque --no-build
dotnet run --project src/Estoque --no-build --no-launch-profile -- --Experimento=disputa
dotnet run --project src/Estoque --no-build --no-launch-profile -- --Experimento=consultas
```

`mktemp -d` cria uma pasta por execução. `trap` solicita sua remoção ao terminar o Bash. Copiamos os arquivos de projeto, os fontes, as migrations e o manifesto. Assim os binários locais não entram no teste. A pasta do editor será montada para leitura.

A compilação vem antes da conferência do modelo. `--no-build` reaproveita essa compilação dentro da mesma rodada. A atualização lê as migrations existentes e as aplica ao banco vazio. Se o modelo não combina com o último snapshot, queremos uma falha. Gerar uma nova migration silenciosamente faria o teste consertar o projeto que deveria avaliar.

As provas de concorrência e contagem usam o modo Development do serviço `dev`. A próxima prova fará as chamadas HTTP à imagem de execução.

## Teste pelo que uma aplicação cliente consegue observar

**Arquivo `scripts/http.sh`**

```bash
#!/usr/bin/env bash
set -euo pipefail
base=${1:?Informe a origem da API de teste}
dir=$(mktemp -d)
trap 'rm -r -- "$dir"' EXIT
curl -fsS --retry 25 --retry-all-errors --retry-delay 1 --max-time 5 \
    "$base/pronto" | jq -e '.banco=="estoque"' >/dev/null

call() {
    local expected=$1 path=$2 status
    shift 2
    status=$(curl -sS --max-time 10 -o "$dir/body" -D "$dir/header" \
        -w '%{http_code}' "$base$path" "$@")
    if [[ $status != "$expected" ]]; then
        echo "$path recebeu $status, esperava $expected" >&2
        exit 1
    fi
}
for mode in retiradas baixas; do
    code=$(cat /proc/sys/kernel/random/uuid)
    input=$(jq -nc --arg x "$code" '{code:$x,balance:3}')
    call 201 /pecas --json "$input"
    id=$(jq -er .id "$dir/body")
    grep -iq "^Location: /pecas/$id[[:space:]]*$" "$dir/header"
    call 409 /pecas --json "$input"
    route=/pecas/$id/$mode
    op=$(cat /proc/sys/kernel/random/uuid)
    order=$(jq -nc --arg x "$op" '{operation:$x,quantity:1}')
    call 400 "$route" --json "$(jq '.quantity=0' <<<"$order")"
    call 204 "$route" --json "$order"
    call 409 "$route" --json "$order"
    call 409 "$route" --json "$(jq '.quantity=4' <<<"$order")"
    call 200 "/pecas/$id"
    jq -e '.balance==2' "$dir/body" >/dev/null
    call 200 "/pecas?after=$((id-1))&limit=1"
    jq -e --argjson id "$id" 'length==1 and .[0].id==$id and
        .[0].balance==2 and .[0].issued==1' "$dir/body" >/dev/null
    echo "OK — $mode preservou saldo e histórico"
done
call 400 '/pecas?limit=101'
```

A função `call` separa cabeçalhos, corpo e código. `-w` envia apenas o status à variável. Não pedimos ao `curl` para tratar `409` como erro de transporte, pois é uma resposta esperada em mais de um caso. `shift 2` preserva para o cliente as opções que vierem depois do status e do caminho.

A ordem dos pedidos importa. Começamos com três unidades e aceitamos a baixa de uma. A repetição tem saldo para passar pela verificação de quantidade. Ela deve ser barrada pela operação duplicada. Depois pedimos quatro, o que excede o saldo. Por fim conferimos tanto a leitura individual quanto o relatório.

O teste roda os mesmos casos nas duas rotas. Os casos escolhidos devem coincidir. O ID ausente teria semântica diferente, como observamos no capítulo 5. Uma comparação que exige igualdade de tudo esconderia essa decisão.

## Execute o ensaio por extenso

Na máquina, abra um novo Bash na raiz do projeto. Use este mesmo terminal até a limpeza. O bloco abaixo agrupa os comandos em um subshell. Se a preparação falhar, `set -e` interrompe a sequência. A limpeza registrada com `trap` ainda será chamada na saída normal do shell.

```bash
# Máquina
(
  set -eu
  ALMOX_PASSWORD=$(docker run --rm --entrypoint cat postgres:18.7-alpine /proc/sys/kernel/random/uuid)
  export ALMOX_PASSWORD
  nome="almox-prova-$$"
  trap 'docker compose -p "$nome" -f compose.yaml -f compose.prova.yaml down --volumes --rmi local' EXIT
  docker compose -p "$nome" -f compose.yaml -f compose.prova.yaml run \
    --rm --build -T -v .:/work:ro dev bash scripts/preparar.sh
  docker compose -p "$nome" -f compose.yaml -f compose.prova.yaml up -d --build api
  docker compose -p "$nome" -f compose.yaml -f compose.prova.yaml run \
    --rm -T -v .:/work:ro dev bash scripts/http.sh http://api:8080
)
echo $?
```

- `-p` separa redes e volumes pelo nome do projeto. `$$` diferencia os processos do shell. Confira em `docker compose ls` se não há uma rodada interrompida com o mesmo nome. Use sempre um nome de ensaio livre.
- `-f` combina as definições na ordem indicada. A variável exportada prevalece sobre a senha de estudo em `.env` somente nesse subshell.
- `run --rm` cria um container temporário para o comando indicado e o retira no fim. `-T` dispensa o terminal interativo. `:ro` protege a árvore de fontes durante a execução. O Compose não publica a porta do serviço `dev` nessas chamadas de `run`.
- `up -d --build api` usa a imagem recém-construída e deixa o servidor em segundo plano. O teste HTTP aguarda por tempo limitado a primeira resposta. Uma espera pela base não garante que a API já esteja pronta.
- `down --volumes --rmi local` descarta o banco, o perfil e as imagens locais desse projeto de prova. Use essa limpeza só no ensaio. A bancada de estudo continua com `./m down` sem remoção de volumes.

Procure duas mensagens de uma retirada aceita na disputa, as contagens `2/1` e `101/1`, as confirmações de saldo e histórico das duas rotas e o código final `0`. Se o teste parar antes da primeira chamada HTTP, confira a restauração e a última migration aplicada. Se chegar à chamada e devolver `500`, leia o erro do servidor antes de mudar a expectativa do teste.

## Guarde o ensaio no projeto

Acrescente o ramo ao script e atualize a ajuda. A função `trial` agrupa os parâmetros repetidos. `trap ... 0` é a forma do shell POSIX de registrar a ação ao sair. O caminho livre `./m dotnet` continua disponível para estudar qualquer comando do SDK.

**Em `m`, substitua**

```sh
    count) fixed "$@"; compose_exec dev dotnet run --project src/Estoque --no-launch-profile -- --Experimento=consultas ;;
    help|-h|--help)
```

**Por**

```sh
    count) fixed "$@"; compose_exec dev dotnet run --project src/Estoque --no-launch-profile -- --Experimento=consultas ;;
    test)
        fixed "$@"
        ALMOX_PASSWORD=$(docker run --rm --entrypoint cat postgres:18.7-alpine /proc/sys/kernel/random/uuid)
        export ALMOX_PASSWORD
        trial() {
            docker compose -p "almox-prova-$$" -f compose.yaml -f compose.prova.yaml "$@"
        }
        trap 'trial down --volumes --rmi local' 0
        trial run --rm --build -T -v .:/work:ro dev bash scripts/preparar.sh
        trial up -d --build api
        trial run --rm -T -v .:/work:ro dev bash scripts/http.sh http://api:8080
        ;;
    help|-h|--help)
```

**Em `m`, substitua**

```sh
  count               Contar comandos da listagem
HELP
```

**Por**

```sh
  count               Contar comandos da listagem
  test                Validar num PostgreSQL descartável
HELP
```

```bash
# Máquina
./m help
./m test
echo $?
./m sql -c "SELECT id,code,balance FROM parts WHERE code='ANEL-42';"
```

O atalho cria um ensaio novo mesmo se o ambiente de estudo estiver parado. Para a última consulta, mantenha ou reinicie a bancada com `./m up`. A linha de estudo deve conservar o cadastro anterior. Um teste que deixa peças novas em seu estoque de aula está usando a base errada.

## Exercício · Um campo que só existe no computador de quem escreveu

Em uma cópia de estudo acrescente `public string? Shelf { get; set; }` a `Part`, sem criar uma migration. Rode `./m test`. Em qual etapa o roteiro deveria parar? Depois remova a propriedade e repita a prova.

**Resposta comentada.** A classe ainda compila. A comparação entre o modelo e o snapshot deve acusar a mudança pendente antes de aplicar o esquema. Para entregar o campo de verdade, precisaríamos criar e revisar a migration, planejar os dados anteriores e testar a leitura por versões distintas. Remova a alteração temporária antes de seguir.

## Fechamento · O que você defenderia numa revisão?

Escreva quatro linhas para a equipe. Diga qual risco merece uma prova automática, qual operação você escolheu, como mediu o resultado e que evidência faria você rever a decisão.

**Uma resposta possível.** Para uma baixa que depende apenas da quantidade, eu escolheria o UPDATE condicional com o comprovante na mesma transação. Com uma unidade, duas conexões produziram uma confirmação e uma saída. Ao repetir uma operação já aceita com saldo suficiente, o erro do comprovante não consumiu a segunda unidade. Se o operador precisar aprovar exatamente a versão que viu, eu voltaria a exigir a versão original.

Não confunda a prova com autorização para expor o serviço. A bancada usa dados fictícios e uma única credencial privilegiada para montar o banco. A API não autentica atendentes. A experiência também não mediu espera por bloqueios sob carga, recuperação após queda na confirmação nem o custo do plano com uma tabela grande. A contagem de uma leitura é o início da investigação do relatório.

**A seguir** · [O trabalho escondido em um comando](08%20-%20O%20trabalho%20escondido%20em%20um%20comando.md)
