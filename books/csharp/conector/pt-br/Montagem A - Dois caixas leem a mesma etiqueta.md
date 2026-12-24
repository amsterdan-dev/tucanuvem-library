# Dois caixas leem a mesma etiqueta

Escreva 500 numa etiqueta. Uma loja leu cinco reais, outra leu quinhentos. O acordo inclui a unidade, além do tipo do campo. Vamos conservar os leitores das duas versões para enxergar uma mudança que o compilador de apenas uma delas deixaria passar.

## O primeiro diretório

Use Bash, um editor e Docker com Compose para contêineres Linux. No Windows, use o Bash do WSL integrado ao Docker. A primeira construção precisa de internet. Parta de uma pasta nova, sem arquivos de outra edição. Se `mkdir` avisar que o nome já existe, escolha outro. Entre na pasta que acabou de criar.

```bash
mkdir conector
cd conector
docker version
docker compose version
```

Cada título **Arquivo** ou **Executável** dá o caminho a partir dessa pasta. Crie as subpastas no editor e salve apenas o bloco seguinte, sem as cercas de Markdown, em UTF-8 sem BOM, com fins de linha Unix (LF). Preserve pontos iniciais e maiúsculas. Termine a última linha com LF, salvo onde estiver indicado “sem quebra final”. Se o editor acrescentar uma quebra ao JSON, os bytes mudam, embora o conteúdo lido seja o mesmo. Os demais blocos desta montagem são comandos para o terminal.

## O que entra na compilação

O projeto diz o que pedimos ao NuGet. A trava registra as versões resolvidas, inclusive as que vieram por outras bibliotecas. O modo bloqueado faz a montagem parar se o pedido e a trava discordarem. Assim uma mudança de biblioteca não se confunde com a mudança do exercício.

### Arquivo `Conector.csproj`

```xml
<Project Sdk="Microsoft.NET.Sdk.Web">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <TreatWarningsAsErrors>true</TreatWarningsAsErrors>
    <ServerGarbageCollection>false</ServerGarbageCollection>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Npgsql" Version="10.0.4" />
  </ItemGroup>
</Project>
```

### Arquivo `packages.lock.json` · sem quebra final

```json
{
  "version": 1,
  "dependencies": {
    "net10.0": {
      "Npgsql": {
        "type": "Direct",
        "requested": "[10.0.4, )",
        "resolved": "10.0.4",
        "contentHash": "m2VCpcU9MKD8lLxTn+YaNIRWd+Gz3y/9wIaM+2ifDF24xZ2Kvvjx4CDB2BIgobr1Gj6a/gsdmfz1sQ+kmd7liw=="
      }
    }
  }
}
```

## O pedido de cada loja

Na primeira leitura procure o campo que carrega a unidade. Mais adiante, mude a versão de um lado só e observe qual leitor ainda entende a resposta. Estes arquivos precisam existir antes de construir a imagem.

### Arquivo `contratos/v1.json`

```json
{
  "openapi": "3.0.3",
  "info": {
    "title": "Conector · consulta de caixa",
    "version": "1.0.0"
  },
  "paths": {
    "/v1/relatorios/{id}": {
      "get": {
        "operationId": "consultarFechamento",
        "parameters": [
          {
            "name": "id",
            "in": "path",
            "required": true,
            "schema": {
              "type": "integer",
              "format": "int32",
              "minimum": 1
            }
          }
        ],
        "responses": {
          "200": {
            "description": "Vendas confirmadas no fechamento",
            "content": {
              "application/json": {
                "schema": {
                  "$ref": "#/components/schemas/Fechamento"
                }
              }
            }
          },
          "404": {
            "description": "Relatório ausente"
          }
        }
      }
    }
  },
  "components": {
    "schemas": {
      "Fechamento": {
        "type": "object",
        "required": [
          "id",
          "totalCentavos"
        ],
        "properties": {
          "id": {
            "type": "integer",
            "format": "int32"
          },
          "totalCentavos": {
            "type": "integer",
            "format": "int32",
            "minimum": 0,
            "description": "Vendas confirmadas em centavos de real, sem as pendentes."
          }
        }
      }
    }
  }
}
```

### Arquivo `contratos/v2.json`

```json
{
  "openapi": "3.0.3",
  "info": {
    "title": "Conector · consulta de caixa",
    "version": "2.0.0"
  },
  "paths": {
    "/v2/relatorios/{id}": {
      "get": {
        "operationId": "consultarExtrato",
        "parameters": [
          {
            "name": "id",
            "in": "path",
            "required": true,
            "schema": {
              "type": "integer",
              "format": "int32",
              "minimum": 1
            }
          }
        ],
        "responses": {
          "200": {
            "description": "Vendas confirmadas no fechamento",
            "content": {
              "application/json": {
                "schema": {
                  "$ref": "#/components/schemas/Extrato"
                }
              }
            }
          },
          "404": {
            "description": "Relatório ausente"
          }
        }
      }
    }
  },
  "components": {
    "schemas": {
      "Extrato": {
        "type": "object",
        "required": [
          "id",
          "valor"
        ],
        "properties": {
          "id": {
            "type": "integer",
            "format": "int32"
          },
          "valor": {
            "$ref": "#/components/schemas/Valor"
          }
        }
      },
      "Valor": {
        "type": "object",
        "required": [
          "unidadesMenores",
          "moeda"
        ],
        "properties": {
          "unidadesMenores": {
            "type": "string",
            "pattern": "^[0-9]+$",
            "description": "Centavos confirmados em base dez."
          },
          "moeda": {
            "type": "string",
            "enum": [
              "BRL"
            ]
          }
        }
      }
    }
  }
}
```

### Arquivo `clientes/caixa.go`

```go
package main

import (
    "context"
    "fmt"
    "os"
    "time"
    antigo "conector.local/antigo"
)

func main() {
    config := antigo.NewConfiguration()
    config.Servers = antigo.ServerConfigurations{{URL: os.Args[1]}}
    cliente := antigo.NewAPIClient(config)
    ctx, encerrar := context.WithTimeout(context.Background(), 5*time.Second)
    defer encerrar()
    dados, _, err := cliente.DefaultAPI.ConsultarFechamento(ctx, 7).Execute()
    if err != nil { panic(err) }
    if dados.Id != 7 { panic("caixa incorreto") }
    fmt.Printf("BRL %d\n", dados.TotalCentavos)
}
```

### Arquivo `clientes/painel.ts`

```typescript
import {Configuration, DefaultApi} from "./sdk/index"
declare const process: {argv: string[]}

async function fechar() {
    const cliente = new DefaultApi(new Configuration({basePath:process.argv[2]}))
    const dados = await cliente.consultarExtrato({id:7}, {signal:AbortSignal.timeout(5000)})
    if (dados.id !== 7 || dados.valor.moeda !== "BRL" ||
        typeof dados.valor.unidadesMenores !== "string" || !/^[0-9]+$/.test(dados.valor.unidadesMenores))
        throw new Error("extrato inválido")
    console.log(dados.valor.moeda + " " + BigInt(dados.valor.unidadesMenores))
}
fechar().catch(erro => { throw erro })
```

## A porta opcional do navegador

Guarde estes dois arquivos para a aula do portal. Use somente o Compose principal nos testes da bancada.

### Arquivo `compose.portal.yaml`

```yaml
services:
  portal:
    build: .
    user: app
    network_mode: bridge
    working_dir: /livro
    volumes: [".:/livro:ro"]
    init: true
    mem_limit: 768m
    cpus: 2
```

### Arquivo `portal.html`

```html
<!doctype html>
<html lang="pt-BR">
<meta charset="utf-8">
<meta name="viewport" content="width=device-width,initial-scale=1">
<title>Conector · Oficina de relatórios</title>
<style>
:root{color-scheme:light dark;--fundo:light-dark(#faf9ec,#11172d);--tinta:light-dark(#11172d,#fff6d8);
--link:light-dark(#075057,#83f6dd)}
*{box-sizing:border-box}
body{background:var(--fundo);color:var(--tinta);font:1.15rem/1.6 system-ui;margin:0 auto;max-width:44rem;padding:clamp(1rem,5vw,3rem)}
h1{font-size:clamp(2rem,8vw,3.75rem);letter-spacing:-.05em;line-height:1.06;margin:.4em 0}
small{font-weight:800;letter-spacing:.12em;color:var(--link)}
a{color:var(--link);text-underline-offset:.2em}
button,select,input{font:inherit;padding:.45rem .65rem;border:2px solid;border-radius:.45rem}
button{background:var(--tinta);color:var(--fundo);cursor:pointer}
form{display:flex;gap:.9rem;align-items:end;flex-wrap:wrap;margin-block:2rem}
label{display:grid;gap:.2rem}
input{width:6rem}pre{white-space:pre-wrap;overflow-wrap:anywhere;border-left:.25rem solid var(--link);padding:1rem}
:focus-visible{outline:.22rem solid var(--link);outline-offset:.23rem}
</style>
<main>
<small>CONECTOR · LABORATÓRIO</small>
<h1>Confira o fechamento</h1>
<p>O caixa 7 tem três vendas confirmadas e uma pendente. Nas duas versões, confira se o recebimento equivale a R$ 7,90. Experimente o 8 para ver uma ausência.</p>
<nav aria-label="Documentação"><a href="/contratos/v1.json">Acordo v1</a> · <a href="/contratos/v2.json">Acordo v2</a> · <a href="/migracao">Guia de mudança</a></nav>
<form>
<label>Versão<select id="versao"><option>v1</option><option>v2</option></select></label>
<label>Caixa<input id="caixa" type="number" min="1" max="99" step="1" value="7" required></label>
<button>Consultar</button>
</form>
<pre aria-live="polite" id="resposta">A consulta usa somente a loja local.</pre>
</main>
<script>
const form = document.querySelector("form")
const saida = document.querySelector("#resposta")
form.addEventListener("submit", async evento => {
  evento.preventDefault()
  const versao = document.querySelector("#versao").value
  const id = document.querySelector("#caixa").valueAsNumber
  const botao = form.querySelector("button")
  botao.disabled = true
  try {
    const contrato = await fetch("/contratos/" + versao + ".json")
    if (!contrato.ok) {
      saida.textContent = "Contrato indisponível. HTTP " + contrato.status
      return
    }
    const doc = await contrato.json()
    const rotas = Object.entries(doc?.paths ?? {})
    const consulta = rotas[0]?.[1]?.get
    if (rotas.length !== 1 || !consulta || typeof consulta !== "object" || Array.isArray(consulta)) {
      saida.textContent = "Esperava uma única rota com consulta GET no contrato."
      return
    }
    const rota = rotas[0][0]
    if (!/^\/v[0-9]+\/relatorios\/\{id\}$/.test(rota)) {
      saida.textContent = "Rota sem o modelo de caixa esperado."
      return
    }
    const url = rota.replace("{id}", String(id))
    const r = await fetch(url)
    saida.textContent = "GET " + url + "\nHTTP " + r.status + "\n" + await r.text()
  } catch (erro) {
    saida.textContent = erro instanceof SyntaxError
      ? "Contrato com JSON inválido."
      : "Falha de comunicação. Confira a bancada e tente novamente."
  } finally { botao.disabled = false }
})
</script>
</html>
```

## Uma sala para o experimento

Siga os dois contratos até `COPY` no Dockerfile. O cliente antigo vira um executável Go e o painel vira JavaScript. Um programa em C# que só imita os dois perde a evidência da leitura pelos clientes verdadeiros. A lista de exclusões limita o que a construção recebe. O volume de leitura deixa as edições das aulas visíveis ao executar o programa sem exigir que se reconstrua a imagem a cada linha.

### Arquivo `.dockerignore`

```text
**
!clientes/
!contratos/
!Conector.csproj
!packages.lock.json
```

### Arquivo `Dockerfile`

```dockerfile
FROM openapitools/openapi-generator-cli:v7.18.0 AS contratos
COPY contratos /entradas
RUN java -jar /opt/openapi-generator/modules/openapi-generator-cli/target/openapi-generator-cli.jar generate \
    -i /entradas/v1.json -g go --additional-properties=packageName=antigo -o /gerados/antigo && \
    java -jar /opt/openapi-generator/modules/openapi-generator-cli/target/openapi-generator-cli.jar generate \
    -i /entradas/v2.json -g typescript-fetch --additional-properties=supportsES6=true -o /gerados/novo

FROM golang:1.27.5-bookworm AS caixa
WORKDIR /caixa
COPY --from=contratos /gerados/antigo .
COPY clientes/caixa.go programa/main.go
RUN go mod edit -module=conector.local/antigo && CGO_ENABLED=0 GOPROXY=off go build -o /cliente ./programa

FROM node:26-bookworm-slim AS painel
WORKDIR /painel
RUN npm install --global --ignore-scripts --no-fund --no-audit typescript@5.9.3
COPY --from=contratos /gerados/novo sdk
COPY clientes/painel.ts .
RUN tsc painel.ts --strict --target ES2022 --module commonjs --outDir /js

FROM mcr.microsoft.com/dotnet/sdk:10.0.405
ENV DOTNET_NOLOGO=1 DOTNET_CLI_TELEMETRY_OPTOUT=1 HOME=/home/app
COPY --from=caixa /cliente /usr/local/bin/caixa
COPY --from=painel /usr/local/bin/node /usr/local/bin/node
COPY --from=painel /js /js
COPY --from=contratos /gerados /gerados
USER app
WORKDIR /home/app
COPY --chown=app:app Conector.csproj packages.lock.json ./
RUN dotnet restore --locked-mode && node --version
WORKDIR /livro
```

### Arquivo `compose.yaml`

```yaml
services:
  db:
    image: postgres:18.7-alpine
    environment:
      POSTGRES_HOST_AUTH_METHOD: trust
      POSTGRES_DB: relatorios
    volumes:
      - banco:/var/lib/postgresql
    healthcheck:
      test: ["CMD-SHELL","pg_isready -U postgres -d relatorios -h 127.0.0.1"]
      interval: 2s
      timeout: 3s
      retries: 40
  dev:
    build: .
    user: app
    working_dir: /livro
    init: true
    volumes:
      - .:/livro:ro
    mem_limit: 768m
    memswap_limit: 768m
    cpus: 2
    environment:
      DOTNET_PROCESSOR_COUNT: 2
      DOTNET_USE_POLLING_FILE_WATCHER: 1
      PG: Host=db;Database=relatorios;Username=postgres;Maximum Pool Size=6;Include Error Detail=false
    depends_on:
      db:
        condition: service_healthy
networks:
  default:
    internal: true
volumes:
  banco:
```

## Como chegar à primeira aula

Procure `Exigir`. A condição que ele verifica vem de cada aula. Uma violação conhecida lança `Prova`. Em `Entrada.txt` procure quem a captura. Se a compilação falha antes disso, ainda não chegamos ao teste da regra.

### Arquivo `Base.cs`

```csharp
global using System.Diagnostics;
global using System.Globalization;
global using System.Net;
global using System.Text;
global using System.Text.Json;
global using Npgsql;

sealed class Prova(string motivo) : Exception(motivo);
static partial class Conector
{
    static void Exigir(bool atende, string criterio)
    {
        if (!atende) throw new Prova(criterio);
    }
    static WebApplication Servidor(bool portal = false)
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        var app = builder.Build();
        app.Urls.Clear();
        app.Urls.Add(portal ? "http://0.0.0.0:5081" : "http://127.0.0.1:0");
        return app;
    }
    static async Task<HttpClient> Cliente(WebApplication app)
    {
        await app.StartAsync();
        return new HttpClient(new HttpClientHandler { AllowAutoRedirect = false })
        {
            BaseAddress = new Uri(app.Urls.Single()), Timeout = TimeSpan.FromSeconds(8)
        };
    }
    static string Arquivo(string caminho) =>
        File.ReadAllText(Path.Combine(Environment.GetEnvironmentVariable("MATERIAL") ?? "/livro", caminho));
}
```

### Arquivo `Entrada.txt`

```text
try
{
    await Conector.AulaETAPA(args[0] == "erro", args[1..]);
    Console.WriteLine("OK  ETAPA");
    return 0;
}
catch (Prova e)
{
    Console.Error.WriteLine($"FALHA ETAPA {e.Message}");
    return 42;
}
```

## O programa que escolhe o programa

Crie a pasta `aulas`. No [capítulo 1](01%20-%20Que%20valor%20a%20loja%20prometeu.md), escreva o bloco C# inteiro em `aulas/01.cs`. Em cada aula seguinte, faça o mesmo com o número correspondente, até `aulas/16.cs`. Conserve as etapas anteriores. Ao pedir 02, o laço copia 01 e 02, e a troca de `ETAPA` por `02` cria o `Program.cs` temporário. Isso impede que a solução da aula 03 conserte a 02 por acidente.

### Arquivo `montar`

```bash
#!/usr/bin/env bash
set -euo pipefail
n=${1:?etapa}; modo=${2:?modo};shift 2
[[ "$n" =~ ^[0-9]{2}$ && -f "aulas/$n.cs" ]] || exit 2
[[ $modo == aula || $modo == erro || $modo == preparar ]] || exit 2
destino=${DESTINO:-$(mktemp -d)}
mkdir -p "$destino"
cp Conector.csproj packages.lock.json Base.cs "$destino"
for ((i=1;i<=10#$n;i++));do
  printf -v f '%02d' "$i"
  cp "aulas/$f.cs" "$destino/"
done
sed "s/ETAPA/$n/g" Entrada.txt > "$destino/Program.cs"
cd "$destino"
dotnet restore --locked-mode --source "$HOME/.nuget/packages" -v:q
dotnet build --disable-build-servers --no-restore -c Release -v:q
[[ "$modo" != preparar ]] || exit 0
exec dotnet bin/Release/net10.0/Conector.dll "$modo" "$@"
```

## Uma falha com endereço

O primeiro defeito esperado é “unidade ausente”. O número 42 é a convenção deste laboratório para uma condição recusada. Falhar por outro motivo também interrompe a execução, por isso o verificador exige o número e a mensagem. Depois roda de novo o caso correto.

### Arquivo `criterios`

```text
01 unidade ausente
02 ausência virou sucesso
03 cliente antigo quebrou
04 incluiu pendências
05 empate perdido
06 precisão perdida
07 retirada precoce
08 chave ambígua
09 recusa escondida
10 conclusão antecipada
11 trabalhador vencido
12 corpo não conferido
13 aviso aplicado duas vezes
14 cota compartilhada
15 exemplo fora de data
16 reenvio perdeu a identidade
```

### Arquivo `validar`

```bash
#!/usr/bin/env bash
set -euo pipefail
provar(){
  local n=$1 destino codigo esperado
  destino=$(mktemp -d)
  DESTINO="$destino" bash montar "$n" preparar
  esperado=$(sed -n "s/^$n //p" criterios)
  [[ -n "$esperado" ]]
  local dll="$destino/bin/Release/net10.0/Conector.dll"
  dotnet "$dll" aula
  codigo=0
  dotnet "$dll" erro >"$destino/erro.log" 2>&1 || codigo=$?
  cat "$destino/erro.log"
  [[ "$codigo" == 42 ]] && grep -Fxq "FALHA $n $esperado" "$destino/erro.log" || { echo "Defeito inesperado em $n"; exit 1; }
  dotnet "$dll" aula
  echo "RECUPERADA $n"
}
if (($#));then for n in "$@";do provar "$n";done
else
  for n in {01..16}; do
    [[ -f "aulas/$n.cs" ]] || { echo "Falta aulas/$n.cs" >&2; exit 1; }
  done
  for n in {01..16}; do provar "$n"; done
fi
```

## O atalho e sua licença

Salve o atalho e leia o ramo `aula`. Você vai abri-lo na primeira aula, depois de usar o comando completo. A licença acompanha o código se você o distribuir.

### Executável `m`

```bash
#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")"
modo=${1:-help}
if (($#)); then shift;fi
dev(){ docker compose run --rm -T dev "$@"; }
case "$modo" in
  aula|erro) dev bash montar "${1:?informe o capítulo com dois dígitos}" "$modo" "${@:2}" ;;
  dotnet) dev dotnet "$@" ;;
  shell) docker compose run --rm dev bash "$@" ;;
  portal) docker compose -f compose.portal.yaml run --rm -T -p 127.0.0.1:5081:5081 portal bash montar 15 aula portal ;;
  up) docker compose up -d --wait db ;;
  down) docker compose down ;;
  sql) docker compose exec -T db psql -U postgres -d relatorios -v ON_ERROR_STOP=1 "$@" ;;
  help) echo './m up | aula NN [argumentos] | erro NN | portal | shell | dotnet [argumentos] | sql [argumentos] | down' ;;
  *) echo 'Use ./m help' >&2;exit 2;;
esac
```

### Arquivo `LICENSE-CODE.txt`

```text
Tucanuvem · Código próprio dos projetos e exemplos dos livros

Este aviso abrange o código original da coleção, inclusive os exemplos nos capítulos.
Os textos, capas, ilustrações e materiais de terceiros têm condições próprias.
Consulte https://tucanuvem.up.railway.app/termos e os avisos específicos de cada projeto.

MIT License

Copyright (c) 2026 Amsterdan Vasconcelos (Tucanuvem)

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
```

## Quem pode executar o quê

Salvar texto não dá permissão de execução. Marque só os arquivos indicados como executáveis. O prefixo `./` escolhe o programa desta pasta. Antes de rodar, leia o que ele encaminha ao Docker.

```bash
chmod +x m
```

## A primeira prova

Ainda na pasta do projeto, confira se o Compose consegue ler a configuração. Isso independe de ter criado as classes das aulas.

```bash
docker compose config --quiet
```

Volte ao [capítulo 1](01%20-%20Que%20valor%20a%20loja%20prometeu.md) no bloco que começa com `sufixo=`. Ignore instruções para extrair outra cópia. Onde a aula pedir que abra um arquivo ainda ausente, crie-o com o bloco daquele capítulo. Tente primeiro com a regra no papel e use o bloco completo para conferir. Depois da construção, com os serviços prontos e `aulas/01.cs` salvo, execute a prova abaixo.

```bash
docker compose run --rm -T dev bash validar 01
```

Procure `FALHA 01 unidade ausente` entre dois sucessos e `RECUPERADA 01` no fim. Se faltou o arquivo, confira o zero inicial e a extensão. Se a prova passou, explique por que um teste que aceitasse todo código diferente de zero aceitaria também uma compilação quebrada. No fim do livro, tire o `01` para verificar todas as aulas salvas.

[Sumário](Sum%C3%A1rio.md) · [Voltar à primeira aula](01%20-%20Que%20valor%20a%20loja%20prometeu.md)
