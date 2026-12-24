# A reserva vista do balcão

Um passageiro recebeu a promessa de um lugar. A cobrança deu certo e a confirmação do assento ainda não voltou. Escreva o que o balcão já sabe e o que só poderá dizer depois da próxima mensagem.

## O primeiro diretório

Use Bash, um editor e Docker com Compose para contêineres Linux. No Windows, use o Bash do WSL integrado ao Docker. A primeira construção precisa de internet. Parta de uma pasta nova, sem arquivos de outra edição. Se `mkdir` avisar que o nome já existe, escolha outro. Entre na pasta que acabou de criar.

```bash
mkdir viagem
cd viagem
docker version
docker compose version
```

Cada título **Arquivo** ou **Executável** dá o caminho a partir dessa pasta. Crie as subpastas no editor e salve apenas o bloco seguinte, sem as cercas de Markdown, em UTF-8 sem BOM, com fins de linha Unix (LF). Preserve pontos iniciais e maiúsculas. Termine a última linha com LF, salvo onde estiver indicado “sem quebra final”. Se o editor acrescentar uma quebra ao JSON, os bytes mudam, embora o conteúdo lido seja o mesmo. Os demais blocos desta montagem são comandos para o terminal.

## O que entra na compilação

O projeto diz o que pedimos ao NuGet. A trava registra as versões resolvidas, inclusive as que vieram por outras bibliotecas. O modo bloqueado faz a montagem parar se o pedido e a trava discordarem. Assim uma mudança de biblioteca não se confunde com a mudança do exercício.

### Arquivo `Viagem.csproj`

```xml
<Project Sdk="Microsoft.NET.Sdk.Web">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <Nullable>enable</Nullable>
    <RestorePackagesWithLockFile>true</RestorePackagesWithLockFile>
    <TreatWarningsAsErrors>true</TreatWarningsAsErrors>
    <ImplicitUsings>enable</ImplicitUsings>
    <StaticWebAssetsEnabled>false</StaticWebAssetsEnabled>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Npgsql" Version="10.0.4" />
    <PackageReference Include="Grpc.AspNetCore" Version="2.85.0" />
    <PackageReference Include="RabbitMQ.Client" Version="7.3.1" />
    <PackageReference Include="OpenTelemetry.Exporter.OpenTelemetryProtocol" Version="1.22.0" />
    <Protobuf Include="passagem.proto" GrpcServices="Both" />
  </ItemGroup>
</Project>
```

### Arquivo `packages.lock.json` · sem quebra final

```json
{
  "version": 1,
  "dependencies": {
    "net10.0": {
      "Grpc.AspNetCore": {
        "type": "Direct",
        "requested": "[2.85.0, )",
        "resolved": "2.85.0",
        "contentHash": "i+PHjG3+aYOVvGLWen0bUGzBaTbfwKtD6ri9DpHZHTOj/0QvK7UmN1q8MF2yZmV67gUHDfq2jIb4KgJBXzVaFw==",
        "dependencies": {
          "Google.Protobuf": "3.36.2",
          "Grpc.AspNetCore.Server.ClientFactory": "2.85.0",
          "Grpc.Tools": "2.85.0"
        }
      },
      "Npgsql": {
        "type": "Direct",
        "requested": "[10.0.4, )",
        "resolved": "10.0.4",
        "contentHash": "m2VCpcU9MKD8lLxTn+YaNIRWd+Gz3y/9wIaM+2ifDF24xZ2Kvvjx4CDB2BIgobr1Gj6a/gsdmfz1sQ+kmd7liw=="
      },
      "OpenTelemetry.Exporter.OpenTelemetryProtocol": {
        "type": "Direct",
        "requested": "[1.22.0, )",
        "resolved": "1.22.0",
        "contentHash": "sSj6QVRBSBfpMJXjJFJRJPr42YInUSXJz2jyFqTpVwM1EOdwOwxblFOoXqqyZYgyxd8FDwShhmarBbLeW1nyxw==",
        "dependencies": {
          "OpenTelemetry": "1.22.0"
        }
      },
      "RabbitMQ.Client": {
        "type": "Direct",
        "requested": "[7.3.1, )",
        "resolved": "7.3.1",
        "contentHash": "7T1rw7ufRTmQlnGMDDo94P9FkHuGID3h8M5s/slOgRQPc0XMnh5fSxl/epAwT31fFJ2G5wFCD+1P8KkhWQO2FA=="
      },
      "Google.Protobuf": {
        "type": "Transitive",
        "resolved": "3.36.2",
        "contentHash": "Ci1q1iJg74qAE5riTA2FbMS0wPbpruPQI/JQ9DrAsRo2VsSxgt1e/pmxGxgrci+pXJEgrSYg2vPl8rrStZkclQ=="
      },
      "Grpc.AspNetCore.Server": {
        "type": "Transitive",
        "resolved": "2.85.0",
        "contentHash": "0ECGrMKizFFYCqgHP7SMcOmC0z3eCIRekExrgp9rPj6Lner+0ZyCTjiArJ6h5vfBV7W13D1ypPY2uwyTkBbnMg==",
        "dependencies": {
          "Grpc.Net.Common": "2.85.0"
        }
      },
      "Grpc.AspNetCore.Server.ClientFactory": {
        "type": "Transitive",
        "resolved": "2.85.0",
        "contentHash": "9rVCh9l2JiGbAfdTHL4unLisUPLtpKpx13M8QgPqarAPWVYlF98my4v5TGnOnFnuSoUvHkq/ObD1sgwKsD4Kkg==",
        "dependencies": {
          "Grpc.AspNetCore.Server": "2.85.0",
          "Grpc.Net.ClientFactory": "2.85.0"
        }
      },
      "Grpc.Core.Api": {
        "type": "Transitive",
        "resolved": "2.85.0",
        "contentHash": "cpYu/nw/QhwHcRZMJbYD8lEllKrdwYMiDS4U3oH61nhYPUMNkcCcef4ulv11svHvTBThYV+ju332N9bCrfe7cQ=="
      },
      "Grpc.Net.Client": {
        "type": "Transitive",
        "resolved": "2.85.0",
        "contentHash": "BPMA5mb96ihVQfXTuIUpC1aie2I0ODBD6QCc0UXYS5zQMK6sJW5yck8NZ2ffvGHfOanWyn2Yg0tJbYY3nV+zIw==",
        "dependencies": {
          "Grpc.Net.Common": "2.85.0"
        }
      },
      "Grpc.Net.ClientFactory": {
        "type": "Transitive",
        "resolved": "2.85.0",
        "contentHash": "JN5nbheButtbUO5kJ/h/JfOnSp5O6/Zf75n019BwC7e1oXfxPPwVolrr98SP4AGYwVDlrR0yn+X/Is2zwAeIzw==",
        "dependencies": {
          "Grpc.Net.Client": "2.85.0"
        }
      },
      "Grpc.Net.Common": {
        "type": "Transitive",
        "resolved": "2.85.0",
        "contentHash": "e+RczhQVHb5MacI1oMTLMK6InZLH22POZcE4gsy5SnolsElLaqhSwEhqm+cF0m4Q1JGmlhjf1nbnKh7sBbjJVg==",
        "dependencies": {
          "Grpc.Core.Api": "2.85.0"
        }
      },
      "Grpc.Tools": {
        "type": "Transitive",
        "resolved": "2.85.0",
        "contentHash": "JpACpJuD56v9MBlgJEakwBLbbDifYwE3fpktbsKMPOI3yvs/VFFQVGnmWatu6mgZSNo7gzFe+TDmda9SOKg+NQ=="
      },
      "OpenTelemetry": {
        "type": "Transitive",
        "resolved": "1.22.0",
        "contentHash": "2If8d0CrCh4QP8xyYCt5vqP/fgtNB6aTAbT/nmsCO05YrP0WTMY1rSSE/BoQR52O3c7cwIPuTb85XQzvHrgtDw==",
        "dependencies": {
          "OpenTelemetry.Api.ProviderBuilderExtensions": "1.22.0"
        }
      },
      "OpenTelemetry.Api": {
        "type": "Transitive",
        "resolved": "1.22.0",
        "contentHash": "jwdJu1EkhXpWXtWGrCXR+/pfp0LgmDnuozKYBrf4qzq89ZMTcCLArMRV0AaNipOv418bSJPIxZlN7fNYNSMQVw==",
        "dependencies": {
          "System.Diagnostics.DiagnosticSource": "11.0.0"
        }
      },
      "OpenTelemetry.Api.ProviderBuilderExtensions": {
        "type": "Transitive",
        "resolved": "1.22.0",
        "contentHash": "pHPXlxF2+beanv9Nvt0YwxLxWNojQ22wiPnXFbd0MG3QyV8sw5V0TdiFdRySobaAu1X2i5m89+TMCx9zQ/EeVA==",
        "dependencies": {
          "OpenTelemetry.Api": "1.22.0"
        }
      },
      "System.Diagnostics.DiagnosticSource": {
        "type": "Transitive",
        "resolved": "11.0.0",
        "contentHash": "+boRR9uSKiIPtFeRLGwO5xylhDF80xpwM+dmk5jgIqqeUKLbujGkGICMTKqQrBzKO6fIp8BU8DV6YZkQukqo3A=="
      }
    }
  }
}
```

## O que cruza a fronteira

O contrato define o formato da conversa. O painel recebe sinais para acompanhar essa conversa. Guarde ambos antes da primeira subida, pois a configuração também faz parte da experiência.

### Arquivo `passagem.proto`

```protobuf
syntax = "proto3";
option csharp_namespace = "Estrada";
package estrada.v1;
service Onibus {
  rpc Reservar (Pedido) returns (Resposta);
}
message Pedido { string viagem = 1; }
message Resposta { bool aceita = 1; string motivo = 2; }
```

### Arquivo `painel.yaml`

```yaml
services:
  painel:
    ports: ["127.0.0.1:18888:18888"]
    networks: [default, tela]
networks:
  tela:
    ipam:
      config:
        - subnet: "${TELA_REDE:-10.217.171.0/28}"
```

## Uma sala para o experimento

Localize banco, intermediário de mensagens e painel. São três perguntas diferentes. O que ficou gravado? O que pode seguir para outro processo? Onde observamos a demora? A existência de um gráfico não confirma uma reserva. A lista de exclusões limita o que a construção recebe. O volume de leitura deixa as edições das aulas visíveis ao executar o programa sem exigir que se reconstrua a imagem a cada linha.

### Arquivo `.dockerignore`

```text
**
!Viagem.csproj
!packages.lock.json
```

### Arquivo `Dockerfile`

```dockerfile
FROM mcr.microsoft.com/dotnet/sdk:10.0.405
ENV DOTNET_NOLOGO=1 DOTNET_CLI_TELEMETRY_OPTOUT=1 HOME=/home/app PATH="/home/app/tools:${PATH}"
USER app
WORKDIR /home/app
COPY --chown=app:app Viagem.csproj packages.lock.json ./
RUN dotnet restore --locked-mode && mkdir -p /home/app/dados
WORKDIR /livro
```

### Arquivo `compose.yaml`

```yaml
services:
  db:
    image: postgres:18.7-alpine
    environment:
      POSTGRES_HOST_AUTH_METHOD: trust
      POSTGRES_DB: viagens
    volumes:
      - banco:/var/lib/postgresql
    healthcheck:
      test: ["CMD-SHELL","pg_isready -U postgres -d viagens -h 127.0.0.1"]
      interval: 2s
      timeout: 3s
      retries: 40
  broker:
    image: rabbitmq:4.4.2-alpine
    hostname: broker
    environment:
      RABBITMQ_DEFAULT_USER: aluno
      RABBITMQ_SERVER_ADDITIONAL_ERL_ARGS: "+S 2:2"
    volumes:
      - segredo:/chave
    entrypoint: ["/bin/sh","-ec"]
    command:
      - |
        test -s /chave/local || cat /proc/sys/kernel/random/uuid > /chave/local
        export RABBITMQ_DEFAULT_PASS="$(cat /chave/local)"
        exec docker-entrypoint.sh rabbitmq-server
    healthcheck:
      test: ["CMD","rabbitmq-diagnostics","-q","check_port_connectivity"]
      interval: 90s
      start_period: 120s
      start_interval: 4s
      timeout: 8s
      retries: 30
  painel:
    image: mcr.microsoft.com/aspire/dashboard@sha256:1a5bf5f466464c4e69e4a9c9de1051fd2e21f37376a66abde2625dc3d1170a6b
    environment:
      ASPIRE_DASHBOARD_UNSECURED_ALLOW_ANONYMOUS: "true"
      DOTNET_PROCESSOR_COUNT: 2
  dev:
    build: .
    user: app
    working_dir: /livro
    init: true
    volumes:
      - .:/livro:ro
      - dados:/home/app/dados
      - segredo:/chave:ro
    mem_limit: 512m
    memswap_limit: 512m
    cpus: 2
    environment:
      DOTNET_PROCESSOR_COUNT: 2
      DOTNET_USE_POLLING_FILE_WATCHER: 1
      PG: Host=db;Database=viagens;Username=postgres;Maximum Pool Size=6;Include Error Detail=false
    depends_on:
      broker:
        condition: service_healthy
      painel:
        condition: service_started
      db:
        condition: service_healthy
networks:
  default:
    internal: true
volumes:
  banco:
  dados:
  segredo:
```

## Como chegar à primeira aula

Procure `Exigir`. A condição que ele verifica vem de cada aula. Uma violação conhecida lança `Prova`. Em `Entrada.txt` procure quem a captura. Se a compilação falha antes disso, ainda não chegamos ao teste da regra.

### Arquivo `Base.cs`

```csharp
global using System.Net;
global using System.Text;
global using System.Text.Json;
global using Npgsql;
global using System.Diagnostics;

sealed class Prova(string motivo) : Exception(motivo);
static partial class Viagem
{
    static void Exigir(bool atende, string criterio)
    {
        if (!atende) throw new Prova(criterio);
    }

    static WebApplication Servidor()
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        var app = builder.Build();
        app.Urls.Clear();
        app.Urls.Add("http://127.0.0.1:0");
        return app;
    }

    static async Task<HttpClient> Cliente(WebApplication app)
    {
        await app.StartAsync();
        return new HttpClient { BaseAddress = new Uri(app.Urls.Single()), Timeout = TimeSpan.FromSeconds(10) };
    }

    static async Task<NpgsqlConnection> Abrir(string usuario, string? banco = null)
    {
        var config = new NpgsqlConnectionStringBuilder(Environment.GetEnvironmentVariable("PG"))
            { Username = usuario };
        if (banco is not null) config.Database = banco;
        var db = new NpgsqlConnection(config.ConnectionString);
        await db.OpenAsync();
        return db;
    }

    static NpgsqlCommand Comando(NpgsqlConnection db, string sql, params object[] valores)
    {
        var cmd = new NpgsqlCommand(sql, db);
        foreach (var valor in valores) cmd.Parameters.AddWithValue(valor);
        return cmd;
    }

    static async Task<int> Alterar(NpgsqlConnection db, string sql, params object[] valores)
    {
        await using var cmd = Comando(db, sql, valores);
        return await cmd.ExecuteNonQueryAsync();
    }

    static async Task<object?> Valor(NpgsqlConnection db, string sql, params object[] valores)
    {
        await using var cmd = Comando(db, sql, valores);
        return await cmd.ExecuteScalarAsync();
    }
}
```

### Arquivo `Entrada.txt`

```text
try
{
    await Viagem.AulaETAPA(args[0] == "erro", args[1..]);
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

Crie a pasta `aulas`. Primeiro termine a montagem até “A primeira prova”. Na volta ao [capítulo 1](01%20-%20O%20pacote%20que%20faltou%20no%20balc%C3%A3o.md), escreva o bloco C# inteiro em `aulas/01.cs`. Em cada aula seguinte, faça o mesmo com o número correspondente, até `aulas/16.cs`. Conserve as etapas anteriores. Ao pedir 02, o laço copia 01 e 02, e a troca de `ETAPA` por `02` cria o `Program.cs` temporário. Isso impede que a solução da aula 03 conserte a 02 por acidente. O programa escolhe uma pasta temporária vazia. Se você indicar `DESTINO`, ele exige uma pasta vazia antes de copiar. Um `02.cs` esquecido ali entraria até na compilação da 01.

### Arquivo `montar`

```bash
#!/usr/bin/env bash
set -euo pipefail
n=${1:?etapa}; modo=${2:?modo};shift 2
[[ $n =~ ^(0[1-9]|1[0-6])$ ]] || { echo "Escolha uma aula de 01 a 16" >&2; exit 2; }
[[ $modo == aula || $modo == erro || $modo == preparar ]] || exit 2
destino=${DESTINO:-$(mktemp -d)}
mkdir -p -- "$destino"
conteudo=$(ls -A -- "$destino")
[[ -z "$conteudo" ]] || { echo "Escolha uma pasta vazia para DESTINO" >&2; exit 2; }
cp Viagem.csproj passagem.proto packages.lock.json Base.cs "$destino"
for ((i=1;i<=10#$n;i++));do
  printf -v f '%02d' "$i"
  [[ -s "aulas/$f.cs" ]] || { echo "Falta aulas/$f.cs ou o arquivo está vazio" >&2; exit 2; }
  cp "aulas/$f.cs" "$destino/"
done
sed "s/ETAPA/$n/g" Entrada.txt > "$destino/Program.cs"
cd "$destino"
dotnet restore --locked-mode --source "$HOME/.nuget/packages" -v:q
dotnet build --disable-build-servers --no-restore -c Release -v:q
[[ "$modo" != preparar ]] || exit 0
exec dotnet bin/Release/net10.0/Viagem.dll "$modo" "$@"
```

## Uma falha com endereço

O primeiro defeito esperado é “promessa sem assento”. O número 42 é a convenção deste laboratório para uma condição recusada. Falhar por outro motivo também interrompe a execução, por isso o verificador exige o número e a mensagem. Depois roda de novo o caso correto.

### Arquivo `criterios`

```text
01 promessa sem assento
02 fronteira aberta
03 reserva inventada
04 reserva repetida
05 recusa mal interpretada
06 destino adivinhado
07 tentativas sem critério
08 confirmação antecipada
09 duas emissões
10 quarto esquecido
11 etapa esquecida
12 dívida escondida
13 recomeço do zero
14 rastro partido
15 pendência invisível
16 cancelamento falso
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
  local dll="$destino/bin/Release/net10.0/Viagem.dll"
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
    [[ -s "aulas/$n.cs" ]] || { echo "Falta aulas/$n.cs" >&2; exit 1; }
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
  up) docker compose up -d --wait db broker painel ;;
  painel) docker compose -f compose.yaml -f painel.yaml run --rm -T dev bash montar 14 aula ;;
  down) docker compose -f compose.yaml -f painel.yaml down ;;
  sql) docker compose exec -T db psql -U postgres -d viagens -v ON_ERROR_STOP=1 "$@" ;;
  help) echo './m up | aula NN [argumentos] | erro NN | shell | dotnet [argumentos] | sql [argumentos] | painel | down' ;;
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

Use Docker Compose 2.20.2 ou posterior. A verificação de saúde da fila usa `start_interval`. Ainda na pasta do projeto, confira se o Compose consegue ler a configuração. Isso independe de ter criado as classes das aulas.

```bash
docker compose config --quiet
```

Volte ao [capítulo 1](01%20-%20O%20pacote%20que%20faltou%20no%20balc%C3%A3o.md) no bloco que começa com `sufixo=`. Ignore instruções para extrair outra cópia. Onde a aula pedir que abra um arquivo ainda ausente, crie-o com o bloco daquele capítulo. Tente primeiro com a regra no papel e use o bloco completo para conferir. O comando abaixo é a mesma validação que fecha a primeira experiência. Guarde-o para quando tiver salvo `aulas/01.cs` e experimentado a oferta incompleta.

```bash
docker compose run --rm -T dev bash validar 01
```

Procure `FALHA 01 promessa sem assento` entre dois sucessos e `RECUPERADA 01` no fim. Se faltou o arquivo, confira o zero inicial e a extensão. Se a prova passou, explique por que um teste que aceitasse todo código diferente de zero aceitaria também uma compilação quebrada. No fim do livro, tire o `01` para verificar todas as aulas salvas.

[Sumário](Sum%C3%A1rio.md) · [Voltar à primeira aula](01%20-%20O%20pacote%20que%20faltou%20no%20balc%C3%A3o.md)
