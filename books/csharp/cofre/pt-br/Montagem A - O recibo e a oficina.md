# O recibo e a oficina

Ana quer saber se a colega pode ver o recibo. Se o nosso teste substituir o banco por uma lista e o depósito por uma pasta, o que ele provará sobre a consulta SQL e a remoção de um objeto depois de uma falha? Vamos manter as duas fronteiras visíveis desde o desenho da bancada.

## O primeiro diretório

Use Bash, um editor e Docker com Compose para contêineres Linux. No Windows, use o Bash do WSL integrado ao Docker. A primeira construção precisa de internet. Parta de uma pasta nova, sem arquivos de outra edição. Se `mkdir` avisar que o nome já existe, escolha outro. Entre na pasta que acabou de criar.

```bash
mkdir cofre
cd cofre
docker version
docker compose version
```

Cada título **Arquivo** ou **Executável** dá o caminho a partir dessa pasta. Crie as subpastas no editor e salve apenas o bloco seguinte, sem as cercas de Markdown, em UTF-8 sem BOM, com fins de linha Unix (LF). Preserve pontos iniciais e maiúsculas. Termine a última linha com LF, salvo onde estiver indicado “sem quebra final”. Se o editor acrescentar uma quebra ao JSON, os bytes mudam, embora o conteúdo lido seja o mesmo. Os demais blocos desta montagem são comandos para o terminal.

## O que entra na compilação

O projeto diz o que pedimos ao NuGet. A trava registra as versões resolvidas, inclusive as que vieram por outras bibliotecas. O modo bloqueado faz a montagem parar se o pedido e a trava discordarem. Assim uma mudança de biblioteca não se confunde com a mudança do exercício.

### Arquivo `Cofre.csproj`

```xml
<Project Sdk="Microsoft.NET.Sdk.Web">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <TreatWarningsAsErrors>true</TreatWarningsAsErrors>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Npgsql" Version="10.0.4" />
    <PackageReference Include="AWSSDK.S3" Version="4.1.100.2" />
  </ItemGroup>
</Project>
```

### Arquivo `packages.lock.json` · sem quebra final

```json
{
  "version": 1,
  "dependencies": {
    "net10.0": {
      "AWSSDK.S3": {
        "type": "Direct",
        "requested": "[4.1.100.2, )",
        "resolved": "4.1.100.2",
        "contentHash": "taRPmS9MAKsL7mbwaeWDq/VHVcSQOUEqC7G7FgztEJP0Ihfc9DTGFUXfRmlYZRo8e1Wo53U0y/KR8WoTR4RLpQ==",
        "dependencies": {
          "AWSSDK.Core": "[4.1.100.2, 5.0.0)"
        }
      },
      "Npgsql": {
        "type": "Direct",
        "requested": "[10.0.4, )",
        "resolved": "10.0.4",
        "contentHash": "m2VCpcU9MKD8lLxTn+YaNIRWd+Gz3y/9wIaM+2ifDF24xZ2Kvvjx4CDB2BIgobr1Gj6a/gsdmfz1sQ+kmd7liw=="
      },
      "AWSSDK.Core": {
        "type": "Transitive",
        "resolved": "4.1.100.2",
        "contentHash": "RFr59X/zFZuhAVDdUOY3O/WKTobh0DYDGwm4XTQojYEMbXKkkdAfIWBXYC60TIRsFJp7GS1cLKErPpRwB/86SQ==",
        "dependencies": {
          "AWSSDK.Extensions.Numerics": "[4.1.100, 5.0.0)",
          "System.IO.Hashing": "11.0.0"
        }
      },
      "AWSSDK.Extensions.Numerics": {
        "type": "Transitive",
        "resolved": "4.1.100",
        "contentHash": "NrBfkUSdDNYI3HmFqPiK0RDVbEnTaXiu29JIPUCqftLhLxaFAy1DaZCzSMQeMSYPI22u+C6mUW6GVOSp7L+lRA=="
      },
      "System.IO.Hashing": {
        "type": "Transitive",
        "resolved": "11.0.0",
        "contentHash": "U+Bv2qCYt6eONi+arSP0QIp4uTO6os6uceBsqiAwruZ+Wo2HrRhO/0tj38M9URJtS+4DhAtT3ka2TGNFYsnhyQ=="
      }
    }
  }
}
```

## Dois destinos para a mesma construção

A fase `dev` prepara o SDK e o cache. É possível começar com um só capítulo. A fase `build` chama a etapa 10 e só será usada na entrega, depois de guardar todas as etapas. Observe como a última imagem recebe só o programa publicado.

Em `/tmp/cache` ficam o projeto e a trava. O primeiro `dotnet restore` baixa os pacotes para a pasta global do NuGet do usuário `app`. É esse mesmo usuário que vai montar as aulas. O parâmetro `--source /tmp/cache` no montador indica uma fonte local. Os pacotes da versão travada já precisam estar na pasta global. Se mudar o projeto ou a trava, reconstrua a imagem com `docker compose build dev` antes de repetir a aula.

### Arquivo `.dockerignore`

```text
*
!Cofre.csproj
!packages.lock.json
!montar
!aulas
!aulas/**
```

### Arquivo `Dockerfile`

```dockerfile
FROM mcr.microsoft.com/dotnet/sdk:10.0.405 AS dev
ENV DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
WORKDIR /livro
COPY --chown=app:app Cofre.csproj packages.lock.json /tmp/cache/
USER app
RUN dotnet restore --locked-mode /tmp/cache/Cofre.csproj
FROM dev AS build
COPY . .
RUN bash montar 10 && dotnet publish /tmp/cofre -o /tmp/saida --no-restore
FROM mcr.microsoft.com/dotnet/aspnet:10.0.16 AS execucao
COPY --from=build /tmp/saida /app
WORKDIR /app
USER app
ENTRYPOINT ["dotnet", "Cofre.dll"]
```

## Por onde passa o recibo

Crie a subpasta `s3`. O simulador fala o protocolo de armazenamento usado pelo cliente. Ele permite exercitar envio e remoção sem conta externa. Isso ainda deixa fora as políticas de acesso de um provedor real. Encontre os volumes que levam as chaves e o acesso ao banco. Eles não devem virar arquivos do seu código.

### Arquivo `s3/Dockerfile`

```dockerfile
FROM python:3.13-slim
RUN pip install --no-cache-dir "moto[server]==5.1.17"
USER 10001
CMD ["moto_server", "-H", "0.0.0.0", "-p", "5000"]
```

### Arquivo `compose.yaml`

```yaml
services:
  preparar:
    image: postgres:18.7-alpine
    entrypoint: ["sh", "-ec"]
    command:
      - |
        umask 077
        if ! test -s /acesso/banco; then
          cat /proc/sys/kernel/random/uuid > /acesso/banco
        fi
        chown 1654:1654 /acesso/banco /chaves
    volumes: [acesso:/acesso, chaves:/chaves]
  db:
    image: postgres:18.7-alpine
    depends_on:
      preparar: {condition: service_completed_successfully}
    environment:
      POSTGRES_PASSWORD_FILE: /acesso/banco
    volumes: [acesso:/acesso:ro, pg:/var/lib/postgresql]
    healthcheck:
      test: ["CMD", "pg_isready", "-h", "127.0.0.1", "-U", "postgres"]
      interval: 2s
      timeout: 3s
      retries: 40
  s3:
    build: ./s3
    healthcheck:
      test: ["CMD", "python", "-c", "import urllib.request; urllib.request.urlopen('http://localhost:5000/')"]
      interval: 2s
      timeout: 3s
      retries: 40
  dev:
    build: {context: ., target: dev}
    environment: {DOTNET_PROCESSOR_COUNT: "2"}
    depends_on: &apoio
      db: {condition: service_healthy}
      s3: {condition: service_healthy}
    volumes: [".:/livro:ro", "acesso:/acesso:ro", "chaves:/chaves"]
    command: ["bash", "validar"]
  bancada:
    profiles: [entrega]
    build: {context: ., target: execucao}
    depends_on: *apoio
    volumes: ["acesso:/acesso:ro", "chaves:/chaves"]
networks:
  default:
    internal: true
volumes:
  acesso:
  pg:
  chaves:
```

## O que uma etapa herda

Crie `aulas/01`. Em cada capítulo, abra “Arquivos da etapa” pelo índice da página e salve só os arquivos ali identificados. Os recortes explicativos da aula servem para leitura. O montador copia os arquivos C# em ordem, substituindo nomes repetidos. A etapa 02 herda `Base.cs` da 01 e troca `Program.cs`. Tente prever quais versões a etapa 03 herdará.

Para montar a aula 03, por exemplo, você precisa de `Program.cs` nas três primeiras pastas. Se faltar a segunda, retome os arquivos da aula 02. Dentro de uma mesma sessão, o destino `/tmp/cofre` precisa estar vazio. Para outra montagem, peça uma pasta nova com `DESTINO=$(mktemp -d) bash montar 03 aula` ou abra outro contêiner. Preserve sua pasta de estudo.

### Arquivo `montar`

```bash
#!/usr/bin/env bash
set -euo pipefail
[[ $# -ge 1 && $# -le 2 && $1 =~ ^(0[1-9]|10)$ ]] || exit 2
[[ $# == 1 || $2 == aula || $2 == erro ]] || exit 2
destino=${DESTINO:-/tmp/cofre}
mkdir -p "$destino"
if [[ -n $(find "$destino" -mindepth 1 -print -quit) ]]; then
    echo "Use um destino vazio." >&2
    exit 2
fi
cp Cofre.csproj packages.lock.json "$destino/"
for n in {01..10}; do
    aula=aulas/$n
    [[ -s $aula/Program.cs ]] || { echo "Falta $aula/Program.cs" >&2; exit 2; }
    cp "$aula"/*.cs "$destino/"
    [[ $aula != aulas/$1 ]] || break
done
if [[ ${2:-} == erro ]]; then
    bash "aulas/$1/defeito" "$destino"
fi
cd "$destino"
dotnet restore --locked-mode -p:NuGetAudit=false --source /tmp/cache
if [[ -n ${2:-} ]]; then
    dotnet build -v:q --no-restore
    exec dotnet bin/Debug/net10.0/Cofre.dll
fi
```

## Como distinguir um defeito de uma interrupção

O modo de erro aplica a alteração do arquivo `defeito` na cópia temporária. A mensagem identifica a regra e o código 42 identifica uma recusa prevista. Compare com uma falha de compilação. Ela impede a prova de acontecer. Guarde a execução completa de `validar` para depois da etapa 10.

Antes de iniciar, o verificador procura `Program.cs` e `defeito` nas dez pastas numeradas. Se uma delas faltar, ele informa o caminho e sai com 2. Depois compara a linha inteira do erro. Na aula 02, por exemplo, `regra sessao` sinaliza que a leitura de Ana divergiu. Se fosse `regra sessao bia`, o ensaio teria errado de pessoa, ainda que o código também fosse 42.

Na recuperação, o programa precisa sair com zero e imprimir a linha que começa por `OK` e o número da aula. Se a execução em modo de erro der `OK`, confira se o trecho procurado pelo `defeito` daquela aula ainda aparece exatamente como foi escrito. Uma substituição sem correspondência pode terminar sem mudar o arquivo.

### Arquivo `validar`

```bash
#!/usr/bin/env bash
set -euo pipefail
regras=(
    ''
    'pulso esperado 204 obtido 200'
    'sessao'
    'ficha trocada esperado 400 obtido 204'
    'bytes esperado 422 obtido 204'
    'escopo SQL'
    'objeto recuperado'
    'outra pessoa esperado 404 obtido 200'
    'ultima vaga'
    'rotacao'
    'compensacao'
)
for n in {01..10}; do
    for item in Program.cs defeito; do
        [[ -s aulas/$n/$item ]] || { echo "Falta aulas/$n/$item" >&2; exit 2; }
    done
done
for n in {01..10}; do
    log=$(mktemp)
    rc=0
    DESTINO=$(mktemp -d) bash montar "$n" erro > "$log" 2>&1 || rc=$?
    if [[ $rc != 42 ]] || ! grep -Fxq "regra ${regras[10#$n]}" "$log"; then
        cat "$log"
        exit 1
    fi
    echo "VERMELHO $n · ${regras[10#$n]}"
    if ! DESTINO=$(mktemp -d) bash montar "$n" aula > "$log" 2>&1 ||
       ! grep -q "^OK $n · " "$log"; then
        echo "Confira a recuperação da aula $n" >&2
        cat "$log"
        exit 1
    fi
    cat "$log"
done
```

### Executável `m`

```bash
#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")"
case "${1:-help}" in
  help) echo 'm build | aula NN | erro NN | validar | shell | dotnet ARG... | parar | descartar' ;;
  build) exec docker compose build dev s3 ;;
  aula|erro) exec docker compose run --rm -T dev bash montar "${2:?use 01 a 10}" "$1" ;;
  validar) exec docker compose run --rm -T dev bash validar ;;
  shell) shift; exec docker compose run --rm dev bash "$@" ;;
  dotnet) shift; exec docker compose run --rm -T dev dotnet "$@" ;;
  parar) exec docker compose down ;;
  descartar) exec docker compose down --volumes ;;
  *) exit 2 ;;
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

## Volte ao balcão

```bash
docker compose config --quiet
```

Se o comando terminar sem mensagem e com sucesso, a composição pôde ser lida. Ainda não sabemos se a API responde. No [capítulo 1](01%20-%20A%20porta%20que%20responde.md), salve primeiro os três arquivos de “Arquivos da etapa”. Continue em “Abra `compose.yaml`”. Na aula seguinte, guarde a nova pasta antes de iniciar os testes. Evite reformatar os exemplos automaticamente. As pequenas substituições em `defeito` usam o texto literal.

Quando as dez pastas estiverem prontas, execute a sequência inteira e confira uma recusa prevista e uma execução correta para cada número.

```bash
docker compose run --rm -T dev bash validar
```

Você também pode usar `./m validar` no lugar desse comando. Escolha uma das formas. Cada execução já monta vinte cópias, duas por aula.

[Sumário](Sum%C3%A1rio.md) · [Voltar à primeira aula](01%20-%20A%20porta%20que%20responde.md)
