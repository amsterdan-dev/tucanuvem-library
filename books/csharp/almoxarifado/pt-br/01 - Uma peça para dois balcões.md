# 1. Uma peça para dois balcões

A última peça sumiu antes do almoço. No ambiente de desenvolvimento, Mauro leva dois minutos para repetir os pedidos. O primeiro dá certo. O segundo recebe “estoque insuficiente”. Ele fecha o chamado com a observação “não consegui reproduzir”.

**Desenhe a ordem dos fatos.** Se o primeiro balcão puder ler o saldo, esperar e só então gravar, em que ponto o segundo balcão precisaria ler para que ambos vissem uma unidade? Guarde o desenho. No capítulo 3 vamos obrigar o programa a parar exatamente aí.

Hoje precisamos de uma primeira evidência mais simples. Se a aplicação grava em um banco e abrimos o terminal SQL em outro, qualquer explicação posterior perde valor. Vamos perguntar o nome da base pelos dois caminhos.

## Duas janelas e dois serviços

Use Bash em Linux, macOS ou WSL com Docker para containers Linux e Compose v2 ou posterior. O primeiro build precisa de rede. Nenhum comando `dotnet` deste livro exige um SDK instalado na máquina.

```bash
# Máquina
docker version
docker compose version
mkdir almoxarifado
cd almoxarifado
mkdir -p dev src/Estoque .config scripts
```

Espere ver cliente e servidor no primeiro comando. Se só o cliente responder, inicie o Docker antes de procurar um defeito no C#. Abra outro terminal na mesma pasta. Vamos chamar as duas janelas de A e B. Use finais de linha LF nos arquivos.

```text
Máquina A ── Docker Compose ── dev   SDK, API e cliente HTTP
Máquina B ── Docker Compose ──  │
                               └── db   PostgreSQL e psql
```

A e B podem entrar no mesmo container `dev`. A API encontra o PostgreSQL pelo nome do serviço `db` na rede do Compose. `localhost` dentro de `dev` volta para o próprio `dev`. O cliente `psql` será executado dentro de `db`.

## Decida o que fica depois de desligar

**Arquivo `.gitignore`**

```text
.env
.env.*
bin/
obj/
*.log
/etapas/
__pycache__/
```

**Arquivo `.gitattributes`**

```text
m text eol=lf
scripts/*.sh text eol=lf
```

O primeiro arquivo mantém configuração local, artefatos e cópias de estudo fora do versionamento. O segundo preserva finais de linha dos scripts ao usar Git. Não é preciso instalar Git para estudar.

**Arquivo `global.json`**

```json
{
  "sdk": {
    "version": "10.0.405",
    "rollForward": "disable"
  }
}
```

O arquivo fixa o SDK do projeto. A imagem fornece essa versão. Com `rollForward` desativado, pedir um SDK ausente produz um erro visível. Nesta bancada usaremos .NET 10 LTS, C# 14 e EF Core 10. Veja a [política de suporte do .NET](https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet-core).

**Arquivo `dev/Dockerfile`**

```dockerfile
FROM mcr.microsoft.com/dotnet/sdk:10.0.405
RUN apt-get update \
    && apt-get install -y --no-install-recommends curl jq python3 \
    && rm -rf /var/lib/apt/lists/* \
    && mkdir -m 1777 /state
ENV HOME=/state/student \
    DOTNET_CLI_HOME=/state/student \
    DOTNET_CLI_TELEMETRY_OPTOUT=1 \
    DOTNET_NOLOGO=1 \
    DOTNET_GENERATE_ASPNET_CERTIFICATE=false \
    DOTNET_USE_POLLING_FILE_WATCHER=1 \
    DOTNET_WATCH_SUPPRESS_LAUNCH_BROWSER=1
WORKDIR /work
USER 1000:1000
ENTRYPOINT ["bash", "-c", "mkdir -p -m 700 \"$HOME\" && exec \"$@\"", "--"]
CMD ["sleep", "infinity"]
```

A imagem traz o compilador, `curl` para chamar a API, `jq` para ler JSON e Python para a conferência dos exemplos. `WORKDIR` fixa a raiz em `/work`. O programa de entrada cria uma pasta privada para o perfil do usuário e executa o comando recebido. O comando padrão mantém o ambiente disponível mesmo quando você parar o servidor.

A pasta de código será compartilhada com o editor. O volume `perfil` preservará o cache de ferramentas e pacotes. Um segundo volume, `dados`, preservará a base.

**Arquivo `compose.yaml`**

```yaml
name: almoxarifado
services:
  db:
    image: postgres:18.7-alpine
    environment:
      POSTGRES_USER: estoque
      POSTGRES_DB: estoque
      POSTGRES_PASSWORD: ${ALMOX_PASSWORD:?Prepare o arquivo .env}
    volumes:
      - dados:/var/lib/postgresql
    healthcheck:
      test: ["CMD", "pg_isready", "-h", "127.0.0.1", "-U", "estoque", "-d", "estoque"]
      interval: 2s
      timeout: 3s
      retries: 30
  dev:
    build: ./dev
    init: true
    user: "${DEV_UID:-1000}:${DEV_GID:-1000}"
    depends_on:
      db:
        condition: service_healthy
    environment:
      ASPNETCORE_ENVIRONMENT: Development
      ConnectionStrings__Estoque: Host=db;Database=estoque;Username=estoque;Password=${ALMOX_PASSWORD:?Prepare o arquivo .env}
    volumes:
      - .:/work
      - perfil:/state
    ports:
      - "127.0.0.1:${ALMOX_PORT:-5096}:5096"
volumes:
  dados:
  perfil:
```

Leia a montagem `.:/work` da esquerda para a direita. A pasta atual aparece dentro do container. Se o SDK criar uma migration ali, ela aparece no editor. A porta 5096 é publicada apenas em loopback. O banco não precisa de uma porta na máquina. Na [imagem do PostgreSQL 18](https://github.com/docker-library/docs/blob/master/postgres/README.md#pgdata) montamos o volume em `/var/lib/postgresql`.

`depends_on` com `service_healthy` faz o Compose esperar pelo teste de disponibilidade do PostgreSQL. `pg_isready` indica que o servidor aceita conexões. Ainda temos de provar que a aplicação consegue executar SQL. O usuário de inicialização deste banco didático tem privilégios amplos. Em um serviço real, separe quem altera o esquema de quem executa a aplicação.

## Gere a configuração uma vez

Faça isso na raiz nova, antes da primeira subida. A senha é exclusiva desta bancada. Não a cole no código nem publique o conteúdo de `.env`. Use um terminal sem rastreamento de comandos.

```bash
# Máquina
(
  set -euC
  umask 077
  password=$(docker run --rm --entrypoint cat postgres:18.7-alpine /proc/sys/kernel/random/uuid)
  printf 'ALMOX_PASSWORD=%s\nDEV_UID=%s\nDEV_GID=%s\n' \
    "$password" "$(id -u)" "$(id -g)" > .env
)
docker compose up -d --build --wait
docker compose ps
```

A primeira chamada usa um container temporário para ler um UUID gerado pelo Linux. `--entrypoint cat` troca o programa inicial. Os parênteses limitam as variáveis ao subshell. `umask 077` restringe o arquivo ao seu usuário. `-C` impede sobrescrever um arquivo existente. `id -u` e `id -g` permitem executar o SDK com o usuário do editor em Linux. Use um usuário comum. O Docker Desktop pode traduzir as permissões da pasta montada.

`-d` deixa os serviços em segundo plano, `--build` atualiza a imagem e `--wait` aguarda a partida. Se 5096 já estiver ocupada, acrescente `ALMOX_PORT=5097` ao `.env` e repita somente o `up`. A porta dentro de `dev` permanece 5096. Para estudar em uma segunda pasta, defina também outro `COMPOSE_PROJECT_NAME` no arquivo.

**Guarde o arquivo com o volume.** O PostgreSQL usa a senha na criação da base. Gerar outro valor depois não troca a senha de um volume já inicializado. Se perder a configuração, recupere a original antes de reiniciar. Não apague o volume para investigar uma falha de login.

## Pergunte ao PostgreSQL

```bash
# Máquina
docker compose exec db psql -X -v ON_ERROR_STOP=1 -U estoque -d estoque \
  -c 'SELECT current_database(), current_user;'
docker compose exec dev dotnet --version
docker compose exec dev bash
```

`exec` abre um processo em um serviço existente. `-X` ignora personalizações de inicialização do `psql`. `-v ON_ERROR_STOP=1` faz o cliente sinalizar erros do roteiro. `-U` escolhe o usuário, `-d` escolhe a base e `-c` executa a instrução. Espere `estoque` nas duas colunas. O segundo comando deve mostrar `10.0.405`. O terceiro abre um Bash. Faça a próxima experiência nele.

```bash
# dev A
pwd
test -w /work && echo 'Posso gravar os fontes'
dotnet --list-runtimes
exit
```

Procure `/work` e `Microsoft.AspNetCore.App 10.0.16`. Se não tiver permissão para gravar, confira os IDs no arquivo local antes de criar fontes pelo SDK.

## Ligue a API ao mesmo banco

**Arquivo `src/Estoque/Estoque.csproj`**

```xml
<Project Sdk="Microsoft.NET.Sdk.Web">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <StaticWebAssetsEnabled>false</StaticWebAssetsEnabled>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Microsoft.EntityFrameworkCore" Version="10.0.16" />
    <PackageReference Include="Microsoft.EntityFrameworkCore.Relational" Version="10.0.16" />
    <PackageReference Include="Npgsql.EntityFrameworkCore.PostgreSQL" Version="10.0.4" />
    <PackageReference Include="Microsoft.EntityFrameworkCore.Design" Version="10.0.16" PrivateAssets="all" />
  </ItemGroup>
</Project>
```

O Web SDK fornece a infraestrutura HTTP. O EF Core sabe acompanhar objetos, interpretar consultas LINQ e organizar escritas. A camada relacional acrescenta operações de banco relacional. O [provedor Npgsql](https://www.npgsql.org/efcore/) traduz para PostgreSQL. O pacote Design será usado para gerar migrations. `PrivateAssets="all"` evita propagá-lo como dependência de consumidores desse projeto. O número de correção do provedor segue o calendário dele.

**Arquivo `src/Estoque/Inventory.cs`**

```csharp
using Microsoft.EntityFrameworkCore;

sealed class Inventory(DbContextOptions<Inventory> options) : DbContext(options)
{
}
```

`Inventory` é o nosso `DbContext`. Ele representa uma unidade de trabalho. Ainda não mapeamos tabelas. O construtor aceita opções fornecidas pelo container de dependências.

**Arquivo `src/Estoque/Program.cs`**

```csharp
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
var connection = builder.Configuration.GetConnectionString("Estoque");
if (string.IsNullOrWhiteSpace(connection))
    throw new InvalidOperationException("Configure ConnectionStrings:Estoque.");

builder.Services.AddDbContext<Inventory>(o => o.UseNpgsql(connection));
var app = builder.Build();

app.MapGet("/pronto", async (Inventory db, CancellationToken ct) =>
{
    var name = await db.Database.SqlQuery<string>(
        $"""SELECT current_database()::text AS "Value" """).SingleAsync(ct);
    return Results.Ok(new { banco = name });
});

app.Run();
```

Os dois sublinhados em `ConnectionStrings__Estoque` representam o separador da chave `ConnectionStrings:Estoque`. `AddDbContext` registra o contexto por escopo. Em uma chamada HTTP comum, duas resoluções no mesmo escopo recebem o mesmo contexto. Em requisições diferentes, cada uma recebe seu contexto. Isso importa porque o [DbContext não admite operações paralelas na mesma instância](https://learn.microsoft.com/en-us/ef/core/dbcontext-configuration/).

`SqlQuery<string>` permite ler um resultado escalar. A composição de `SingleAsync` exige uma única linha e o alias `"Value"` permite ao EF referenciar a coluna no SQL externo. O token do pedido acompanha a operação. Não precisamos de uma tabela de peças para testar o caminho completo.

```bash
# Máquina A
docker compose exec dev dotnet build src/Estoque
docker compose exec dev dotnet run --project src/Estoque --no-launch-profile -- --urls http://0.0.0.0:5096
```

`build` restaura os pacotes e compila. `--no-launch-profile` evita depender de perfis do editor. Depois de `--` estão argumentos da aplicação. O servidor escuta nas interfaces do container. A publicação da porta na máquina segue restrita pelo Compose.

```bash
# Máquina B
docker compose exec dev bash
```

```bash
# dev B
base=http://127.0.0.1:5096
curl -i "$base/pronto"
curl -fsS "$base/pronto" | jq -e '.banco=="estoque"'
```

A primeira chamada reúne cabeçalhos e corpo. Espere `200`. Na segunda, `-f` sinaliza erro HTTP, `-sS` conserva mensagens de falha sem o medidor e `jq -e` sinaliza uma comparação falsa. Espere `true`. O `psql` entrou pelo próprio container do banco. A requisição fez o caminho pela rede, pelo provedor e pelo contexto. O nome bate nas duas leituras. Dois servidores diferentes podem ter bases com o mesmo nome. No próximo capítulo, procure pelo SQL a peça cadastrada pela API e compare o ID e o saldo. Isso ainda não comprova que existe uma tabela ou que o usuário pode alterá-la.

## Confira a alteração que seu editor gravou

Pare o servidor de A com Ctrl+C. Deixe B aberto. Em A, volte a executar a aplicação com o monitor de mudanças do SDK.

```bash
# Máquina A
docker compose exec dev dotnet watch --project src/Estoque run --no-launch-profile -- --urls http://0.0.0.0:5096
```

No editor, troque temporariamente `banco = name` por `banco = name.ToUpperInvariant()` em `Program.cs`. Salve e aguarde o aviso do monitor. A imagem usa verificação periódica de arquivos para que o SDK perceba mudanças mesmo em pastas montadas. Repita `curl -fsS "$base/pronto"` em B. Se vir `ESTOQUE`, a nova instrução foi executada. Restaure `banco = name` e confirme o retorno a `estoque`. Algumas alterações exigem reiniciar o processo.

Se o monitor não notar a edição, confira dentro de B com `grep 'banco =' src/Estoque/Program.cs`. Se o texto antigo ainda estiver lá, investigue a pasta aberta no editor e a montagem. Se o texto novo estiver lá, confira o build e se a requisição alcança o servidor correto.

## Só agora encurte os comandos

Pare o monitor em A com Ctrl+C e saia de B com `exit`. Na máquina, execute `docker compose down`. Os volumes continuam disponíveis. Vamos guardar as operações recorrentes em um arquivo chamado `m`, sem alterar os comandos globais do terminal.

**Arquivo `m`**

```sh
#!/bin/sh
set -eu
CDPATH= cd "$(dirname "$0")"

compose_exec() {
    if [ -t 0 ] && [ -t 1 ]; then
        docker compose exec "$@"
    else
        docker compose exec -T "$@"
    fi
}

fixed() {
    [ "$#" -eq 0 ] || { echo "Consulte ./m help" >&2; exit 2; }
}

command=${1:-help}
if [ "$#" -gt 0 ]; then shift; fi
case "$command" in
    up) fixed "$@"
        if [ ! -e .env ]; then
            password=$(docker run --rm --entrypoint cat postgres:18.7-alpine /proc/sys/kernel/random/uuid)
            (umask 077; set -C; printf 'ALMOX_PASSWORD=%s\nDEV_UID=%s\nDEV_GID=%s\n' \
                "$password" "$(id -u)" "$(id -g)" > .env)
            unset password
        fi
        docker compose up -d --build --wait ;;
    down) fixed "$@"; docker compose down ;;
    shell) fixed "$@"; compose_exec dev bash ;;
    dotnet) compose_exec dev dotnet "$@" ;;
    sql) compose_exec db psql -X -v ON_ERROR_STOP=1 -U estoque -d estoque "$@" ;;
    build) compose_exec dev dotnet build src/Estoque "$@" ;;
    watch) fixed "$@"; compose_exec dev dotnet watch --project src/Estoque run --no-launch-profile -- --urls http://0.0.0.0:5096 ;;
    run) fixed "$@"; compose_exec dev dotnet run --project src/Estoque --no-launch-profile -- --urls http://0.0.0.0:5096 ;;
    help|-h|--help)
        cat <<'HELP'
Uso: ./m comando [argumentos]
  up | down | shell   Preparar, parar ou abrir a bancada
  dotnet [opções]     Usar toda a CLI do SDK
  sql [opções]        Abrir o psql ou passar um comando
  build [opções]      Compilar a aplicação
  watch               Acompanhar alterações no código
  run                 Executar na porta interna 5096
HELP
        ;;
    *) echo "Comando desconhecido. Consulte ./m help" >&2; exit 2 ;;
esac
```

`compose_exec` usa `-T` quando a entrada ou a saída é redirecionada. `"$@"` preserva os argumentos separados, até um caminho com espaços. `fixed` rejeita parâmetros em operações de forma fixa. A preparação só cria `.env` se o arquivo faltar. Nas próximas partidas use a configuração existente.

```bash
# Máquina
chmod +x m
./m help
./m up
./m sql -c 'SELECT current_database();'
./m build -warnaserror
./m dotnet new console --dry-run -o 'pasta de teste'
./m run
```

Para repetir a experiência de recarga, escolha `./m watch` no lugar de `./m run`. Um servidor por vez pode escutar nessa porta. `--dry-run` permite observar a criação sem gravar os arquivos. Para adaptar um comando da documentação, mantenha tudo depois de `dotnet`. `dotnet new console --help` em `dev` equivale a `docker compose exec dev dotnet new console --help` ou `./m dotnet new console --help` na máquina. Escolha uma forma. Para manter variáveis entre pedidos use `./m shell` em B.

## Exercício · A API parou ou o banco parou?

Pare só o processo da API em A. Em B, na máquina, use `./m shell`, repita `curl -i http://127.0.0.1:5096/pronto` dentro de `dev` e volte com `exit`. Na máquina execute `./m sql -c 'SELECT 1;'`. Qual dos dois deve falhar? Como retomar amanhã?

**Resposta comentada.** A conexão HTTP falha porque o processo terminou. A consulta devolve 1. Para encerrar a bancada use `./m down`. Antes de retomar, confira se o `.env` original está na pasta. Se o arquivo sumiu, recupere-o primeiro. O atalho `./m up` geraria outra senha, mas o volume guardaria a anterior. Com a configuração original, execute `./m up`, depois `./m run` e consulte `/pronto` de novo. O sucesso de `./m sql` sozinho não testa a conexão usada pela API. Se o teste SQL também falhar, veja `docker compose ps` antes de investigar o mapeamento. No próximo capítulo vamos acrescentar uma tabela e descobrir quem pode impedir a duplicação de um código.

**A seguir** · [A primeira migration e o código repetido](02%20-%20A%20primeira%20migration%20e%20o%20c%C3%B3digo%20repetido.md)
