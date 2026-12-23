# 7. O pacote que saiu da máquina

O teste com `WebApplicationFactory` passa. Outra pessoa recebe a imagem do serviço e informa que a primeira chamada nem sequer chega ao balcão. O nome do serviço resolve? A aplicação escuta na porta combinada? O arquivo publicado contém as dependências certas?

Vamos reproduzir a entrega na própria máquina, com uma rede e dois processos separados. O cliente conhecerá apenas endereços, cabeçalhos e JSON.

## Peça uma identificação antes de enviar uma caixa

Uma tentativa de conexão recusada logo na partida pode significar apenas que o servidor ainda não abriu a porta. Um `404` qualquer também pode vir de uma rota errada. Vamos exigir um sinal específico da aplicação.

**Em `src/Shipping/Program.cs`, substitua**

```csharp
app.MapQuoteRoutes();
app.Run();
```

**Por**

```csharp
app.MapQuoteRoutes();
app.MapGet("/pronto", () => Results.Ok(new { service = "expedicao" }));
app.Run();
```

A rota diz que este processo consegue responder. Não mede saúde de uma transportadora externa. Podemos sondá-la mais de uma vez sem criar etiquetas.

## Separe compilação de execução

**Arquivo `.dockerignore`**

```text
**
!global.json
!src/Shipping/*.cs
!src/Shipping/*.csproj
```

**Arquivo `Dockerfile`**

```dockerfile
FROM mcr.microsoft.com/dotnet/sdk:10.0.405 AS build
WORKDIR /work
COPY global.json .
COPY src/Shipping/*.csproj src/Shipping/
RUN dotnet restore src/Shipping
COPY src/Shipping/*.cs src/Shipping/
RUN dotnet publish src/Shipping -c Release --no-restore -o /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0.16
WORKDIR /app
COPY --from=build /app .
USER $APP_UID
ENTRYPOINT ["dotnet", "Shipping.dll"]
```

O primeiro estágio restaura as dependências antes de copiar os fontes. A seleção explícita evita misturar o `obj` gerado em `dev` com os caminhos de pacotes do estágio de compilação. `publish` prepara o resultado em `/app`. O estágio final recebe esse diretório e executa com o usuário da imagem de runtime. Não precisa compilar nem enxergar nosso diretório de testes.

**Arquivo `compose.prova.yaml`**

```yaml
services:
  api:
    build: .
    environment:
      ASPNETCORE_ENVIRONMENT: Production
      ASPNETCORE_HTTP_PORTS: 8080
  client:
    build: ./dev
    volumes:
      - ./scripts/rede.sh:/prova/rede.sh:ro
    command: ["bash", "/prova/rede.sh", "http://api:8080"]
```

Este arquivo funciona sozinho. O cliente reutiliza a imagem de ferramentas. Recebe apenas o roteiro de rede para leitura. Na rede criada pelo Compose, `api` resolve para o serviço do servidor. Dentro do cliente, `127.0.0.1` apontaria para o próprio cliente. A porta 8080 fica na rede da prova, sem publicação no computador.

## Escreva um cliente que não importe nossas classes

**Arquivo `scripts/rede.sh`**

```bash
#!/usr/bin/env bash
set -euo pipefail
base=${1:?Informe o endereço da API}
tmp=$(mktemp -d)
trap 'rm -r -- "$tmp"' EXIT

# Só repetimos a sondagem de leitura enquanto o servidor inicia.
ready=
for i in {1..50}; do
    if curl -fs --max-time 2 "$base/pronto" | jq -e '.service=="expedicao"' >/dev/null; then
        ready=yes
        break
    fi
    sleep 0.2
done
test "$ready" = yes || { echo 'API indisponível' >&2; exit 1; }

post() {
    local name=$1 status=$2 path=$3 actual
    shift 3
    actual=$(curl -sS --max-time 5 -o "$tmp/$name" -D "$tmp/$name.h" \
        -w '%{http_code}' -X POST "$base/$path" "$@")
    if [[ $actual != "$status" ]]; then
        echo "$name recebeu $actual, esperava $status" >&2
        exit 1
    fi
}

id=$(cat /proc/sys/kernel/random/uuid)
data=$(jq -nc --arg id "$id" '{shipment:$id,grams:501}')
post first 200 etiquetas --json "$data"
post again 200 etiquetas --json "$data"
for file in first again; do
    jq -e --arg id "$id" --arg file "$file" '
        if .shipment != $id then error("\($file) devolveu outra remessa")
        elif .grams != 501 then error("\($file) deveria devolver 501 g")
        elif (.number|type) != "number" then error("\($file) exige number numérico")
        elif .number <= 0 or .number != (.number|floor) then
            error("\($file) exige number inteiro positivo")
        else true end' "$tmp/$file" >/dev/null
done
if [[ $(jq .number "$tmp/first") != $(jq .number "$tmp/again") ]]; then
    echo 'A repetição mudou o número da etiqueta.' >&2
    exit 1
fi
post conflict 409 etiquetas --json "$(jq '.grams=502' <<<"$data")"
grep -iq '^Content-Type: application/problem+json' "$tmp/conflict.h"
jq -e '.status==409' "$tmp/conflict" >/dev/null
post recovered 200 etiquetas --json "$data"
jq -e --slurpfile original "$tmp/first" '. == $original[0]' "$tmp/recovered" >/dev/null
post broken 400 etiquetas --json '{'
echo 'OK — repetição, conflito e JSON inválido'

post quote 201 cotacoes/501
key=$(jq -er '.id' "$tmp/quote")
grep -iq "^Location: /cotacoes/$key[[:space:]]*$" "$tmp/quote.h"
curl -fsS --max-time 5 "$base/cotacoes/$key" |
    jq -e --arg id "$key" '.id==$id and .grams==501 and .cents==1440' >/dev/null
echo 'OK — criação e leitura da cotação'
```

Leia a função `post` como um pequeno protocolo. Os três primeiros argumentos dão nome à resposta, status esperado e caminho. `shift 3` deixa os demais argumentos para o `curl`. Registramos corpo e cabeçalhos em arquivos diferentes e capturamos o código. Uma resposta `409` pode ser o resultado correto. Por isso não usamos `-f` nesses pedidos.

A única repetição automática fica na sondagem de prontidão. Depois dela existem dois envios deliberados da mesma remessa. Se o cliente repetisse silenciosamente qualquer `POST`, perderíamos a capacidade de contar as tentativas. Os limites de tempo evitam uma espera infinita.

O JSON agora é lido por `jq`. Renomear `number` no servidor sem avisar ao cliente pode deixar o teste com os tipos C# compartilhados verde. Este cliente exige o campo no contrato publicado. Ainda precisamos do teste interno que observa a contagem real no depósito. Duas respostas iguais, sozinhas, não demonstram que um parceiro cobrou uma única vez.

## Depois da recusa, qual etiqueta sobrou?

A requisição com 502 g precisa falhar. Mas um programa defeituoso poderia trocar o peso guardado antes de responder com o conflito. Para separar essas versões, repita o pedido de 501 g **depois** da recusa. `--slurpfile` carrega o primeiro JSON numa lista. Há um único documento, por isso usamos a posição zero. Compare o objeto inteiro, incluindo o número original. Essa leitura externa mostra o que o próximo cliente obteria. No capítulo 10 também vamos contar registros no banco.

## Faça a prova por extenso

Use um Bash na raiz do projeto. Confira em `docker compose ls` se não há um projeto anterior com o nome de ensaio que você vai usar. O bloco cria um nome temporário e remove os recursos desse projeto ao sair. Mantenha a bancada de desenvolvimento com o nome próprio.

```bash
# Máquina
(
  set -eu
  trial_id=$(docker run --rm --entrypoint cat mcr.microsoft.com/dotnet/sdk:10.0.405 /proc/sys/kernel/random/uuid)
  name="exp-rede-${trial_id:?}"
  echo "Ensaio $name" >&2
  trap 'docker compose -p "$name" -f compose.prova.yaml down --volumes --rmi local' EXIT
  docker compose -p "$name" -f compose.prova.yaml up -d --build api
  docker compose -p "$name" -f compose.prova.yaml run --rm --build -T client
)
echo $?
```

Geramos um UUID exclusivo do ensaio e o reutilizamos até a limpeza. Isso evita escolher o mesmo nome de uma rodada que terminou sem remover os recursos. A expressão `${trial_id:?}` interrompe o comando se o identificador estiver vazio.

O subshell limita o alcance de `set -e` e da limpeza. `-p` identifica o projeto e `-f` seleciona o arquivo. O servidor sobe em segundo plano. O cliente roda uma vez, informa o resultado e é removido. A limpeza descarta somente a rede, os serviços, os volumes e as imagens locais associados ao nome da prova. Evite usar `down --volumes` na bancada de estudo.

Procure duas mensagens e o código zero.

```text
OK — repetição, conflito e JSON inválido
OK — criação e leitura da cotação
```

Se a primeira mensagem não aparecer, comece pela identificação do servidor e pelo primeiro status divergente. Quando ambos os envios devolvem 200, `first` identifica a primeira resposta e `again` a repetição. O cliente indica qual campo da etiqueta viola o acordo antes de remover as respostas temporárias. Se apenas a segunda mensagem faltar, procure o cabeçalho `Location` e o valor de `cents`. Para investigar a inicialização antes da limpeza, rode os comandos em sequência em um terminal separado com nome próprio e use `docker compose -p "$name" -f compose.prova.yaml logs api` enquanto o projeto ainda estiver ativo. Ao terminar, execute a limpeza daquele mesmo nome.

## Guarde a prova independente

O atalho reaproveita os parâmetros do Compose por meio de uma função. No shell do script, `trap … 0` registra a limpeza na saída.

**Em `m`, substitua**

```sh
    run) fixed "$@"; dev dotnet run --project src/Shipping --no-launch-profile -- --urls http://0.0.0.0:5097 ;;
    help|-h|--help)
```

**Por**

```sh
    run) fixed "$@"; dev dotnet run --project src/Shipping --no-launch-profile -- --urls http://0.0.0.0:5097 ;;
    wire) fixed "$@"
        trial_id=$(docker run --rm --entrypoint cat mcr.microsoft.com/dotnet/sdk:10.0.405 /proc/sys/kernel/random/uuid)
        project="exp-rede-${trial_id:?}"
        echo "Ensaio $project" >&2
        trial() {
            docker compose -p "$project" -f compose.prova.yaml "$@"
        }
        trap 'trial down --volumes --rmi local' 0
        trial up -d --build api
        trial run --rm --build -T client ;;
    help|-h|--help)
```

**Em `m`, substitua**

```sh
  run                 Iniciar a API na porta interna 5097
HELP
```

**Por**

```sh
  run                 Iniciar a API na porta interna 5097
  wire                Testar Release pela rede isolada
HELP
```

```bash
# Máquina
./m help
./m test --minimum-expected-tests 28
./m wire
./m down
```

`./m test` exige a bancada ligada. `./m wire` pode ser executado também em uma pasta nova, sem `./m up`. A primeira prova roda a suíte de desenvolvimento. A segunda constrói e testa a entrega local.

## Exercício · O defeito que a suíte em memória deixa passar

No mesmo projeto de estudo, use `./m up` para religar a bancada que parou no fim da prova. Em `compose.prova.yaml`, altere temporariamente apenas a porta de escuta de `api` para 8081. Mantenha o cliente em 8080. Rode `./m test` e depois `./m wire`. Restaure 8080, repita `./m wire` e encerre com `./m down`.

**Resposta comentada.** O servidor em memória não consulta esse arquivo. A imagem pode compilar e o processo pode estar vivo sem atender no endereço contratado. O cliente encerra com `API indisponível` antes do primeiro envio. Um teste pequeno na rede revelou uma falha que nenhum dos 28 testes anteriores tinha motivo para encontrar.

## Revisão do primeiro bloco

Pegue o caderno de investigação. Para cada caso, escolha a verificação mais barata que ainda consegue observar o defeito. Essa é uma forma prática de aplicar a [pirâmide de testes discutida por Ham Vocke](https://martinfowler.com/articles/practical-test-pyramid.html).

| Defeito introduzido | Evidência que o denuncia |
| --- | --- |
| Chave nova a cada tentativa | Duas etiquetas no depósito após uma perda de resposta |
| Arredondamento para baixo | Preço de 501 g |
| Cotação válida no instante de expiração | Objeto ainda disponível no relógio controlado |
| Desconto indevido entre 1.001 e 2.000 g | Capacidade insuficiente e exemplo fixo de 1.001 g |
| Conflito convertido em pedido inválido | Status observado pelo cliente em memória |
| Porta diferente da contratada | Falha de prontidão pela rede |

Bia agora pode repetir um pedido no mesmo processo. Se o servidor reiniciar, o depósito em memória desaparece. Se a transportadora real não reconhecer a chave, a garantia também desaparece. Antes de mudar o armazenamento, vamos registrar a representação que um consumidor independente recebe hoje.

**A seguir** · [A cotação que o balcão conhece](08%20-%20A%20cota%C3%A7%C3%A3o%20que%20o%20balc%C3%A3o%20conhece.md)
