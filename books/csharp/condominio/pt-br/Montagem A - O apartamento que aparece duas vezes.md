# O apartamento que aparece duas vezes

Dois prédios podem ter um apartamento 42. Se uma busca recebe apenas o número, nenhum índice rápido corrige a pergunta incompleta. Antes de escrever a consulta, diga quem informou o prédio e quem tem autoridade para confirmá-lo.

## O primeiro diretório

Use Bash, um editor e Docker com Compose para contêineres Linux. No Windows, use o Bash do WSL integrado ao Docker. A primeira construção precisa de internet. Parta de uma pasta nova, sem arquivos de outra edição. Se `mkdir` avisar que o nome já existe, escolha outro. Entre na pasta que acabou de criar.

```bash
mkdir condominio
cd condominio
docker version
docker compose version
```

Cada título **Arquivo** ou **Executável** dá o caminho a partir dessa pasta. Crie as subpastas no editor e salve apenas o bloco seguinte, sem as cercas de Markdown, em UTF-8 sem BOM, com fins de linha Unix (LF). Preserve pontos iniciais e maiúsculas. Termine a última linha com LF, salvo onde estiver indicado “sem quebra final”. Se o editor acrescentar uma quebra ao JSON, os bytes mudam, embora o conteúdo lido seja o mesmo. Os demais blocos desta montagem são comandos para o terminal.

## O que entra na compilação

O projeto diz o que pedimos ao NuGet. A trava registra as versões resolvidas, inclusive as que vieram por outras bibliotecas. O modo bloqueado faz a montagem parar se o pedido e a trava discordarem. Assim uma mudança de biblioteca não se confunde com a mudança do exercício.

### Arquivo `Condominio.csproj`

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
    <PackageReference Include="Microsoft.EntityFrameworkCore" Version="10.0.16" />
    <PackageReference Include="Microsoft.EntityFrameworkCore.Relational" Version="10.0.16" />
    <PackageReference Include="Npgsql.EntityFrameworkCore.PostgreSQL" Version="10.0.4" />
  </ItemGroup>
</Project>
```

### Arquivo `packages.lock.json` · sem quebra final

```json
{
  "version": 1,
  "dependencies": {
    "net10.0": {
      "Microsoft.EntityFrameworkCore": {
        "type": "Direct",
        "requested": "[10.0.16, )",
        "resolved": "10.0.16",
        "contentHash": "qwoVrgJ22rLp++53XnK5LFG8xlPjIGggfjOITfwnOlzKdq5toumDSDMQED89e7m7q5N3esanEqkUaanW5EaYTw==",
        "dependencies": {
          "Microsoft.EntityFrameworkCore.Abstractions": "10.0.16",
          "Microsoft.EntityFrameworkCore.Analyzers": "10.0.16"
        }
      },
      "Microsoft.EntityFrameworkCore.Relational": {
        "type": "Direct",
        "requested": "[10.0.16, )",
        "resolved": "10.0.16",
        "contentHash": "tIg2/qG9bgBhksejMon7Qm79H6p+pQZms28Z9u7qKaSFLExEzgLiPyYtjb0rn2ENkUHshtuNDYnCfBvSa/EwJA==",
        "dependencies": {
          "Microsoft.EntityFrameworkCore": "10.0.16"
        }
      },
      "Npgsql.EntityFrameworkCore.PostgreSQL": {
        "type": "Direct",
        "requested": "[10.0.4, )",
        "resolved": "10.0.4",
        "contentHash": "KRFbmHOn260bgSSQTKZsKtvEFW1k1AaZUtb/IPmW31M47qMkzAOglP7FHQgMeqpZeMJ2rjRwczfEUP5lyWUAdA==",
        "dependencies": {
          "Microsoft.EntityFrameworkCore": "[10.0.15, 11.0.0)",
          "Microsoft.EntityFrameworkCore.Relational": "[10.0.15, 11.0.0)",
          "Npgsql": "10.0.4"
        }
      },
      "Microsoft.EntityFrameworkCore.Abstractions": {
        "type": "Transitive",
        "resolved": "10.0.16",
        "contentHash": "T2kfP0qUwgENbmSFgWUhzFeUw8UPXd+RVFju3lQCcGtYhTWZ3XSUy/jypA/FSVagvb1zqZzVPtLMmSJRGQIFlA=="
      },
      "Microsoft.EntityFrameworkCore.Analyzers": {
        "type": "Transitive",
        "resolved": "10.0.16",
        "contentHash": "dsNCStcFi8YYnW3XYCdhNaMtba5AGmSbTFM0VYxz6rzWGVffxkGn7o2QdMBIGdhv3foexwbWhXRkgkXP5btdVg=="
      },
      "Npgsql": {
        "type": "Transitive",
        "resolved": "10.0.4",
        "contentHash": "m2VCpcU9MKD8lLxTn+YaNIRWd+Gz3y/9wIaM+2ifDF24xZ2Kvvjx4CDB2BIgobr1Gj6a/gsdmfz1sQ+kmd7liw=="
      }
    }
  }
}
```

## Uma sala para o experimento

Localize o usuário padrão de `Abrir`. Fazer o exercício inteiro como administrador pode esconder justamente uma restrição que deveria bloquear o acesso. Compare a identidade de quem abre a conexão com a de quem preparou o banco. A lista de exclusões limita o que a construção recebe. O volume de leitura deixa as edições das aulas visíveis ao executar o programa sem exigir que se reconstrua a imagem a cada linha.

### Arquivo `.dockerignore`

```text
**
!Condominio.csproj
!packages.lock.json
```

### Arquivo `Dockerfile`

```dockerfile
FROM mcr.microsoft.com/dotnet/sdk:10.0.405
ENV DOTNET_NOLOGO=1 DOTNET_CLI_TELEMETRY_OPTOUT=1 HOME=/home/app PATH="/home/app/tools:${PATH}"
USER app
WORKDIR /home/app
COPY --chown=app:app Condominio.csproj packages.lock.json ./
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
      POSTGRES_DB: oficinas
    volumes:
      - banco:/var/lib/postgresql
    healthcheck:
      test: ["CMD-SHELL","pg_isready -U postgres -d oficinas -h 127.0.0.1"]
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
      - dados:/home/app/dados
    mem_limit: 512m
    memswap_limit: 512m
    cpus: 2
    environment:
      DOTNET_PROCESSOR_COUNT: 2
      DOTNET_USE_POLLING_FILE_WATCHER: 1
      PG: Host=db;Database=oficinas;Username=postgres;Maximum Pool Size=6;Include Error Detail=false
    depends_on:
      db:
        condition: service_healthy
networks:
  default:
    internal: true
volumes:
  banco:
  dados:
```

## Como chegar à primeira aula

Procure `Exigir`. A condição que ele verifica vem de cada aula. Uma violação conhecida lança `Prova`. Em `Entrada.txt` procure quem a captura. Se a compilação falha antes disso, ainda não chegamos ao teste da regra.

### Arquivo `Base.cs`

```csharp
global using System.Net;
global using System.Security.Claims;
global using System.Text;
global using System.Text.Json;
global using Microsoft.EntityFrameworkCore;
global using Npgsql;
global using System.Diagnostics;

sealed class Prova(string motivo) : Exception(motivo);
static partial class Condominio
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

    static async Task<NpgsqlConnection> Abrir(string usuario = "atendente", string? banco = null)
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
    await Condominio.AulaETAPA(args[0] == "erro", args[1..]);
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

Crie a pasta `aulas`. Termine a montagem até “A primeira prova”. Na volta ao [capítulo 1](01%20-%20Duas%20fichas%20com%20o%20mesmo%20n%C3%BAmero.md), escreva o bloco C# inteiro em `aulas/01.cs`. Em cada aula seguinte, faça o mesmo com o número correspondente, até `aulas/16.cs`. Conserve as etapas anteriores. Ao pedir 02, o laço copia 01 e 02, e a troca de `ETAPA` por `02` cria o `Program.cs` temporário. Isso impede que a solução da aula 03 conserte a 02 por acidente. Quando não indicamos `DESTINO`, o script cria uma pasta temporária. Se escolher uma pasta, use uma vazia. Um arquivo esquecido ali poderia alterar a compilação.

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
cp Condominio.csproj packages.lock.json Base.cs "$destino"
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
exec dotnet bin/Release/net10.0/Condominio.dll "$modo" "$@"
```

## Uma falha com endereço

O primeiro defeito esperado é “ficha da vizinha”. O número 42 é a convenção deste laboratório para uma condição recusada. Falhar por outro motivo também interrompe a execução, por isso o verificador exige o número e a mensagem. Depois roda de novo o caso correto. `RECUPERADA 01` indica que o caminho correto passou de novo em outro processo. Essa palavra sozinha não garante que os dados sobreviveram. Na aula 14 vamos conferir banco e arquivo ainda na mesma execução, antes de reconstruir a bancada.

### Arquivo `criterios`

```text
01 ficha da vizinha
02 contexto incoerente
03 permissão emprestada
04 filtro removido
05 consulta ampla
06 sessão contaminada
07 catálogo trocado
08 resposta cruzada
09 anexo trocado
10 trabalho revogado
11 cota excedida
12 abertura prematura
13 cópia misturada
14 troca incompleta
15 resíduo após saída
16 plantão inconsistente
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
  local dll="$destino/bin/Release/net10.0/Condominio.dll"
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
  up) docker compose up -d --wait db ;;
  down) docker compose down ;;
  sql) docker compose exec -T db psql -U postgres -d oficinas -v ON_ERROR_STOP=1 "$@" ;;
  help) echo './m up | aula NN [argumentos] | erro NN | shell | dotnet [argumentos] | sql [argumentos] | down' ;;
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

Volte ao [capítulo 1](01%20-%20Duas%20fichas%20com%20o%20mesmo%20n%C3%BAmero.md) no bloco que começa com `sufixo=`. Ignore instruções para extrair outra cópia. Onde a aula pedir que abra um arquivo ainda ausente, crie-o com o bloco daquele capítulo. Tente primeiro com a regra no papel e use o bloco completo para conferir. Depois da construção, com os serviços prontos e `aulas/01.cs` salvo, execute a prova abaixo.

```bash
docker compose run --rm -T dev bash validar 01
```

Procure `FALHA 01 ficha da vizinha` entre dois sucessos e `RECUPERADA 01` no fim. Se faltou o arquivo, confira o zero inicial e a extensão. Se a prova passou, explique por que um teste que aceitasse todo código diferente de zero aceitaria também uma compilação quebrada. No fim do livro, tire o `01` para verificar todas as aulas salvas.

[Sumário](Sum%C3%A1rio.md) · [Voltar à primeira aula](01%20-%20Duas%20fichas%20com%20o%20mesmo%20n%C3%BAmero.md)
