# 13. A última caixa do dia

A máquina de desenvolvimento executou o serviço e a suíte passou. A equipe do depósito agora quer saber se a imagem que receberá tem o que precisa para inicializar o banco, escolher a transportadora e recuperar uma cotação. Uma fábrica em memória não observa uma porta mal configurada nem um arquivo ausente na imagem publicada.

## Construa o que vai rodar

Primeiro limite o contexto de construção. Deixe de fora os perfis pessoais, as pastas de compilação e o próprio banco. O primeiro estágio usa o SDK e restaura os projetos antes de copiar os fontes. Uma edição em um método pode aproveitar a camada de restauração. O segundo recebe a publicação Release e inicia a API com o usuário sem privilégios da imagem.

**Arquivo `.dockerignore`**

```text
**
!global.json
!src/
src/**
!src/Freight/
!src/Desk/
src/*/**
!src/Freight/*.csproj
!src/Freight/*.cs
!src/Desk/*.csproj
!src/Desk/*.cs
```

**Arquivo `Dockerfile`**

```dockerfile
FROM mcr.microsoft.com/dotnet/sdk:10.0.405 AS build
WORKDIR /work
COPY global.json .
COPY src/Freight/*.csproj src/Freight/
COPY src/Desk/*.csproj src/Desk/
RUN dotnet restore src/Desk
COPY src/Freight/*.cs src/Freight/
COPY src/Desk/*.cs src/Desk/
RUN dotnet publish src/Desk --no-restore -c Release -o /out

FROM mcr.microsoft.com/dotnet/aspnet:10.0.16
WORKDIR /app
COPY --from=build /out .
USER $APP_UID
ENTRYPOINT ["dotnet", "Desk.dll"]
```

O cliente é outro container. Ele usará o nome do serviço `api` na rede interna. Se tentasse `localhost`, procuraria o servidor dentro de si mesmo. A porta interna é 8080. Nenhuma porta do ensaio precisa ser publicada no computador.

**Arquivo `compose.rede.yaml`**

```yaml
services:
  api:
    build: .
    environment:
      ASPNETCORE_HTTP_PORTS: 8080
  client:
    build: ./dev
    depends_on: [api]
    volumes:
      - ./scripts/rede.sh:/proof/rede.sh:ro
    command: ["bash", "/proof/rede.sh"]
networks:
  default:
    internal: true
```

`depends_on` ordena a inicialização. O primeiro pedido pode chegar antes de a porta abrir. Por isso a sondagem de prontidão tenta de novo. O cliente monta um pedido inválido, um sem cobertura e a caixa que motivou a integração da Serra. Nos casos com erro comercial, queremos ler o status. Nos casos em que qualquer erro HTTP deve interromper o ensaio, usamos `-f`.

**Arquivo `scripts/rede.sh`**

```bash
#!/usr/bin/env bash
set -euo pipefail
base=http://api:8080
curl -fsS --retry 15 --retry-delay 1 --retry-connrefused --max-time 5 "$base/pronto" |
    jq -e '.service == "cotador"'

post() {
    local path=$1 expected=$2 body=${3:-} code
    code=$(curl -sS --max-time 8 -H 'Content-Type: application/json' \
        -o /tmp/reply -w '%{http_code}' -d "$body" "$base$path")
    if [[ $code != "$expected" ]]; then
        echo "$path respondeu $code. Esperávamos $expected." >&2
        exit 1
    fi
    echo "$path $code"
}

check_offer() {
    local grams=$1 zone=$2 carrier=$3 cents=$4
    post /cotacoes 201 "$(jq -nc --argjson g "$grams" --arg z "$zone" '{grams:$g,zone:$z}')"
    jq -e --arg c "$carrier" --argjson price "$cents" \
        '.carrier==$c and .cents==$price and .status=="Pending"' /tmp/reply
    local id
    id=$(jq -er .id /tmp/reply)
    curl -fsS --max-time 8 "$base/cotacoes/$id" |
        jq -e --slurpfile sent /tmp/reply '.==$sent[0]'
}
check_offer 1001 serra norte 1681
check_offer 10000 cidade norte 9420
check_offer 10001 cidade sul 5850
check_offer 19844 serra serra 3900
post /cotacoes 422 '{"grams":19845,"zone":"serra"}'
post /cotacoes 400 '{"grams":0,"zone":"cidade"}'
post /cotacoes 422 '{"grams":30000,"zone":"serra"}'
post /cotacoes 201 '{"grams":10001,"zone":"serra"}'
jq -e '.carrier == "serra" and .cents == 2859 and .status == "Pending"' /tmp/reply
path="/cotacoes/$(jq -er .id /tmp/reply)"
post "$path/acietar" 404
curl -fsS --max-time 8 "$base$path" |
    jq -e --arg id "${path##*/}" '.id==$id and .status=="Pending"'
post "$path/aceitar" 200
jq -e '.status=="Accepted"' /tmp/reply
post "$path/aceitar" 200
jq -e '.status=="Accepted"' /tmp/reply
post "$path/recusar" 409
check() {
    curl -fsS --max-time 8 "$base$1" | jq -e --arg id "${1##*/}" --arg status "$2" \
        '.id==$id and .status==$status and .carrier=="serra" and .cents==2859'
}
check "$path" Accepted
post /cotacoes 201 '{"grams":10001,"zone":"serra"}'
second="/cotacoes/$(jq -er .id /tmp/reply)"
test "$second" != "$path"
post "$second/recusar" 200
jq -e '.status=="Declined"' /tmp/reply
post "$second/recusar" 200
jq -e '.status=="Declined"' /tmp/reply
post "$second/aceitar" 409
check "$second" Declined
check "$path" Accepted
echo "Cotação confirmada na imagem Release."
```

```bash
# Máquina
(
  set -eu
  id=$(docker run --rm --network none --entrypoint cat mcr.microsoft.com/dotnet/sdk:10.0.405 /proc/sys/kernel/random/uuid)
  project="cotador-ensaio-${id:?}"
  echo "Ensaio $project"
  trap 'docker compose -p "$project" -f compose.rede.yaml down --volumes --rmi local' EXIT
  docker compose -p "$project" -f compose.rede.yaml up --build --abort-on-container-exit --exit-code-from client
)
```

O SDK gera um identificador aleatório para distinguir o ensaio de outras bancadas. O Compose constrói os serviços e devolve o código do cliente. Observe os 201 das ofertas cobertas, o 422 para falta de cobertura e o 400 para peso inválido. A ação escrita como `acietar` deve devolver 404 e manter a proposta pendente. Aceitar duas vezes devolve 200 nas duas tentativas. Inverter a decisão produz 409. Espere “Cotação confirmada na imagem Release.” e confira `echo $?` logo após o bloco. O resultado esperado é zero. O `trap` encerra o ensaio e remove os recursos locais. A base temporária desaparece com o servidor.

A função `check_offer` confere o preço e a transportadora esperados na criação. Em seguida, `--slurpfile` lê a resposta guardada e põe o objeto na primeira posição de uma lista. O `GET` precisa devolver o mesmo objeto, mesmo que a ordem das propriedades mude. A comparação impede que um recibo correto na criação esconda uma leitura de outra cotação.

## Transforme a prova em uma rotina

**Em `m`, substitua**

```bash
        dev dotnet test --project tests/Checks --filter-class "$1" --minimum-expected-tests 1 ;;
    watch) fixed "$@"; dev dotnet watch --project src/Desk run --no-launch-profile -- --urls http://0.0.0.0:5550 ;;
    sql) fixed "$@"; dev dotnet test --project tests/Checks --filter-class QueryTests --output Detailed --minimum-expected-tests 5 ;;
    help|-h|--help)
```

**Por**

```bash
        dev dotnet test --project tests/Checks --filter-class "$1" --minimum-expected-tests 1 ;;
    watch) fixed "$@"; dev dotnet watch --project src/Desk run --no-launch-profile -- --urls http://0.0.0.0:5550 ;;
    wire) fixed "$@"
        id=$(docker run --rm --network none --entrypoint cat mcr.microsoft.com/dotnet/sdk:10.0.405 /proc/sys/kernel/random/uuid)
        project="cotador-rede-${id:?}"
        echo "Ensaio $project" >&2
        lab() { docker compose -p "$project" -f compose.rede.yaml "$@"; }
        trap 'lab down --volumes --rmi local' EXIT
        lab up --build --abort-on-container-exit --exit-code-from client ;;
    sql) fixed "$@"; dev dotnet test --project tests/Checks --filter-class QueryTests --output Detailed --minimum-expected-tests 5 ;;
    help|-h|--help)
```

**Em `m`, substitua**

```bash
  sql                 Inspecionar o SQL das consultas comparadas
  watch               Rodar a API com recarga na porta interna 5550
HELP
        ;;
```

**Por**

```bash
  sql                 Inspecionar o SQL das consultas comparadas
  watch               Rodar a API com recarga na porta interna 5550
  wire                Conferir a imagem Release em uma rede privada
HELP
        ;;
```

```bash
# Máquina
./m help
./m wire
./m down
```

O atalho mostra o nome exclusivo do projeto de rede antes de iniciar. A função `lab` guarda as opções comuns e o `trap` pede a limpeza ao sair. A última linha para a bancada de estudo. Para retomar, rode `./m up` e `./m watch`. O volume de perfil conserva o arquivo SQLite entre partidas. Se quiser descartar as cotações fictícias **e** o cache da bancada, confira o nome do projeto e use `docker compose down --volumes` na raiz correspondente.

A execução de laboratório não oferece autenticação, contato real com transportadoras, entrega externa, backups ou evolução do esquema. A linha em `Dispatch` registra uma intenção. Enviar a solicitação para outro sistema com segurança diante de repetições exigiria uma nova fronteira de trabalho.

## Dois orçamentos iguais, duas decisões diferentes

Compare os dois endereços que o cliente guarda. As caixas têm o mesmo peso, vão para a mesma região e recebem o mesmo preço. Joana pode aceitar uma proposta e recusar a outra. Se o serviço usasse apenas o preço para procurar a decisão anterior, qual leitura denunciaria a confusão?

**Resposta comentada.** O roteiro exige dois identificadores. Repete o aceite na primeira cotação e a recusa na segunda. Depois das tentativas de inversão volta aos dois endereços. A segunda ficha continua recusada e a primeira continua aceita. Cada uma precisa conservar seu próprio número, a transportadora e os 2.859 centavos.

## Exercício final · Uma mudança que não cabe na cadeia

Chega uma última mensagem. “Amanhã queremos a cotação mais barata entre as disponíveis, com a embalagem incluída em todas. Em empate, mantenham a preferência comercial.” Antes de criar outra classe, escolha uma caixa que reprove a política atual. Anote também que fornecedor deveria ser consultado mesmo depois de o primeiro aceitar.

**Resposta comentada.** Use dez quilos para a cidade. O Norte com desconto e embalagem cobra 9.420 centavos. O Sul cobra 800 + 100 × 50 e, com a embalagem, chega a 5.950. A cadeia atual devolve o Norte cedo demais. Uma seleção por menor preço precisa reunir todas as ofertas elegíveis com os mesmos serviços, excluir recusas, comparar os centavos e aplicar a preferência no empate. Reaproveite os adaptadores. Na nova seleção, preserve a embalagem do Norte e envolva o Sul e a Serra em `Wrapped` uma vez cada. Para 10.001 g na serra, só a Serra atende e a embalagem leva o preço de 2.859 a 3.009.

Teste o desempate na cidade com 1.367 g. O Norte arredonda 1.667 × 0,90 para 1.500 centavos. O Sul cobra 800 + 14 × 50, também 1.500. Com a embalagem, ambos chegam a 1.650. O preço sozinho esconde o resultado. Confira se o fornecedor escolhido foi o Norte. Com mais um grama, o Norte cobra 1.651 e o Sul ganha a disputa com os mesmos 1.650.

Mantenha a regra antiga para a filial que ainda exige prioridade. Defina com a equipe o que fazer diante de uma falha técnica antes de prometer o menor preço.

## Volte ao cartão

Joana tira o cartão, confere um quilo e o coloca de volta. O primeiro teste de 1.001 gramas ainda passa. A fórmula de quilos iniciados não precisou conhecer onças, SQLite ou HTTP. A fita ganhou um preço próprio porque a ordem da conta importava. O repositório genérico saiu da aplicação porque a consulta revelou o custo de materializar cedo demais.

Ao terminar a próxima revisão de código, tente responder a três perguntas. Que decisão ficou mais fácil de mudar? Que exemplo derrubaria a alternativa anterior? Que parte agora custa mais para entender? A resposta pode justificar manter uma interface, remover uma camada ou encerrar a discussão com uma função de cinco linhas.

[Voltar ao sumário](Sum%C3%A1rio.md)
