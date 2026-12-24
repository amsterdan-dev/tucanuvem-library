# 1. Da proposta ao primeiro ambiente

Lia enviou uma proposta para criar um grupo no Recife. A tela confirmou o recebimento. Rui procurou o grupo pelo nome e não encontrou nada. Ele deve tentar de novo mais tarde ou avisar que o site quebrou?

## Mapa do capítulo

- Ler o quadro de Event Storming do autor e distinguir uma intenção de um fato.
- Atribuir a proposta e a decisão a módulos diferentes dentro do mesmo backend.
- Criar a API e o migrador em .NET 10 a partir de uma pasta vazia.
- Subir PostgreSQL 18 no Docker e aplicar a primeira migration com DbUp.
- Verificar a reaplicação do migrador e a prontidão da API.

## Propor um grupo e publicar um grupo

Quando Lia envia o pedido, ela ainda precisa esperar pela moderação. Vamos reservar uma parte do programa para cuidar das propostas e dos grupos, chamada Meetings. Outra parte, Administration, vai cuidar da decisão. Cada uma é um módulo.

Kamil Grzybek apresenta o fluxo num quadro de *Event Storming*. Comece pelo canto esquerdo da faixa de Meetings. O cartão azul pede uma ação, o amarelo indica qual objeto participa e o laranja registra o que aconteceu. Na faixa de Administration, há caminhos para aprovar e rejeitar. A seta pontilhada mostra a decisão de aprovação voltando a Meetings. [Event Storming no projeto original](https://github.com/kgrzybek/modular-monolith-with-ddd/blob/91c8ef24b4cb6ef558c95d8267fa07d68c7059f8/README.md#23-event-storming)

![Quadro da proposta. Meetings recebe o pedido e registra a proposta. Administration recebe o pedido de avaliação e decide entre aprovar e rejeitar. A aprovação volta para Meetings.](imagens/proposta-de-grupo.jpg)

*Figura 1. Criação de um grupo no quadro de Event Storming. Kamil Grzybek, licença MIT.*

Um **comando** expressa a intenção de mudar algo. Propor o grupo pode falhar quando os dados enviados são inválidos. Um **evento** descreve algo que ocorreu. A proposta foi registrada depois que o comando teve sucesso. Uma **política** liga um fato a uma próxima ação. Quando a proposta é registrada, ela deve seguir para avaliação em Administration. O quadro ajuda a localizar a regra onde ela faz sentido e a formular uma pergunta de teste para cada ação.

### Uma aplicação e duas responsabilidades

A figura de arquitetura do autor mostra uma API acima dos módulos. A API será a entrada HTTP. Meetings será dono da proposta enviada e da publicação do grupo. Administration será dono da decisão de moderação. A propriedade aparece nas operações de escrita. Se Administration quiser que o grupo seja publicado, comunica a aprovação. A criação do grupo é um efeito que Meetings aplica ao processar essa notícia. [Visão geral da arquitetura](https://github.com/kgrzybek/modular-monolith-with-ddd/blob/91c8ef24b4cb6ef558c95d8267fa07d68c7059f8/README.md#31-high-level-view) · [ADR do monólito modular](https://github.com/kgrzybek/modular-monolith-with-ddd/blob/91c8ef24b4cb6ef558c95d8267fa07d68c7059f8/docs/architecture-decision-log/0002-use_modular-monolith-system-architecture.md)

![Visão geral do autor. Uma API atende os módulos Registrations, UserAccess, Meetings, Administration e Payments. Cada módulo tem sua área de dados e participa da integração por eventos.](imagens/arquitetura-geral.png)

*Figura 2. Visão de alto nível do MyMeetings. Kamil Grzybek, licença MIT.*

A caixa inferior da figura representa um barramento de eventos dentro da aplicação. Imagine que Meetings grave a proposta e o processo pare antes de avisar Administration. A outbox dará ao módulo um registro persistente para retomar essa entrega. Também vamos precisar decidir como o destinatário trata uma mensagem que chegou duas vezes. Essas situações ajudam a explicar por que os padrões de integração fazem parte do projeto.

Nesta etapa, vamos criar os schemas de Meetings e Administration em um único PostgreSQL. Um schema dá um endereço aos dados de cada módulo. As permissões do banco e as dependências no código é que permitem aplicar fronteiras mais fortes. O laboratório começa com um usuário local compartilhado e com o host HTTP. Os agregados, o cadastro, a aprovação e o catálogo entram nos capítulos seguintes.

## 1. Crie a solução numa pasta vazia

Use Docker com Compose V2 e Bash. Você pode editar os arquivos no Zed. O SDK roda no container, e o comando usa seu UID e GID para criar os arquivos com as permissões do seu usuário.

```bash
mkdir mymeetings-livro
cd mymeetings-livro

docker run --rm \
  --user "$(id -u):$(id -g)" \
  --env DOTNET_CLI_HOME=/tmp/mymeetings-dotnet \
  --mount "type=bind,source=$PWD,target=/workspace" \
  --workdir /workspace \
  mcr.microsoft.com/dotnet/sdk:10.0.405 sh -ec '
    dotnet new sln --name MyMeetings --format slnx
    dotnet new web --name MyMeetings.Api --output src/MyMeetings.Api --framework net10.0 --no-restore
    dotnet new console --name MyMeetings.DatabaseMigrator --output src/MyMeetings.DatabaseMigrator --framework net10.0 --no-restore
    dotnet sln MyMeetings.slnx add src/MyMeetings.Api src/MyMeetings.DatabaseMigrator
    dotnet add src/MyMeetings.Api package Npgsql --version 10.0.4 --no-restore
    dotnet add src/MyMeetings.DatabaseMigrator package Npgsql --version 10.0.4 --no-restore
    dotnet add src/MyMeetings.DatabaseMigrator package dbup-postgresql --version 7.0.1 --no-restore
  '

mkdir -p src/MyMeetings.DatabaseMigrator/Migrations
```

`MyMeetings.slnx` agrupa os projetos. A API permanece em execução para receber requisições. O migrador prepara o banco e termina. Cada executável tem suas próprias referências. O Npgsql conecta ambos ao PostgreSQL. O DbUp seleciona e aplica os scripts pendentes e só é usado pelo migrador. [Npgsql 10.0.4](https://www.nuget.org/packages/Npgsql/10.0.4) · [DbUp para PostgreSQL 7.0.1](https://www.nuget.org/packages/dbup-postgresql/7.0.1)

Crie `global.json` na raiz. O SDK tem versão `10.0.405`. O `net10.0` nos projetos determina as APIs disponíveis na compilação. O runtime ASP.NET Core que executa a API tem outra numeração, `10.0.16`. Os dois números aparecem nas imagens do Dockerfile. [Downloads do .NET 10](https://dotnet.microsoft.com/en-us/download/dotnet/10.0) · [Seleção do SDK com global.json](https://learn.microsoft.com/dotnet/core/tools/global-json)

```json
{
  "sdk": {
    "version": "10.0.405",
    "rollForward": "disable",
    "allowPrerelease": false
  }
}
```

Crie `.gitignore` e `.dockerignore` para deixar o `.env` local fora do Git e do contexto de build.

```bash
cat > .gitignore <<'GITIGNORE'
.env
**/bin/
**/obj/
GITIGNORE

cat > .dockerignore <<'DOCKERIGNORE'
.git
.env
**/bin
**/obj
DOCKERIGNORE
```

## A senha pertence ao seu ambiente

O banco vai receber uma senha na primeira partida. Se o gerador falhar e ainda assim criarmos `.env`, a próxima execução poderá aceitar um arquivo vazio. Vamos separar a geração da gravação. Para experimentar sem mostrar o valor, conte os caracteres. Cada um dos 24 bytes ocupa duas posições em hexadecimal.

```bash
# Encontros · exercício
docker run --rm --network none node:24-bookworm-slim node -e \
  "console.log(require('node:crypto').randomBytes(24).toString('hex').length)"
mkdir -p scripts
```

Espere `48`. Crie `scripts/local-key.sh`. A função só instala o arquivo depois de verificar o resultado. `umask 077` limita o acesso. O comando `ln` falha se alguém já tiver criado o destino nesse intervalo.

```bash
# Encontros · scripts/local-key.sh
# Carregue com source. Não imprima valores de configuração.
random_hex() {
    local bytes=$1 value
    value=$(docker run --rm --network none node:24-bookworm-slim node -p \
        "require('node:crypto').randomBytes(Number(process.argv[1])).toString('hex')" "$bytes") || return 1
    [[ $value =~ ^[0-9a-f]+$ && ${#value} == $((2 * bytes)) ]] || return 1
    printf '%s' "$value"
}

# Gere antes de gravar. Um link só instala o temporário se o destino continuar livre.
install_key() (
    set -eu
    umask 077
    local file=$1 bytes=$2 prefix=${3:-} value temp
    if [[ -e $file || -L $file ]]; then
        if [[ ! -f $file || ! -s $file || -L $file ]]; then
            echo "Confira $file. Recupere o original ou mova o arquivo vazio antes de repetir." >&2
            exit 1
        fi
        exit 0
    fi
    value=$(random_hex "$bytes") || exit 1
    temp=$(mktemp "$file.XXXXXXXX") || exit 1
    trap 'rm -f -- "$temp"' EXIT
    printf '%s%s\n' "$prefix" "$value" > "$temp" || exit 1
    ln -- "$temp" "$file"
)
```

Execute na raiz. O Compose vai ler o valor quando subir os serviços. A repetição preserva o arquivo. Se uma tentativa anterior gravou a variável vazia, recupere a configuração original antes de abrir um volume existente. Em uma pasta nova, mova o arquivo inválido para fora da pasta e repita. Uma senha gerada agora não altera a do banco já inicializado.

```bash
# Encontros · exercício
bash -ec 'source scripts/local-key.sh; install_key .env 24 MYMEETINGS_DB_PASSWORD='
```

## 2. Dê ao banco uma primeira versão

Crie `src/MyMeetings.DatabaseMigrator/Migrations/001_create_module_schemas.sql`. Nesta etapa, cada schema reserva um espaço para os dados de um módulo. As tabelas entram quando tivermos comportamentos para persistir.

```sql
CREATE SCHEMA meetings;
CREATE SCHEMA administration;
```

Abra `src/MyMeetings.DatabaseMigrator/MyMeetings.DatabaseMigrator.csproj` e acrescente este bloco dentro de `<Project>`, ao lado dos grupos existentes. O SDK copia os scripts para a pasta publicada, de onde o migrador vai lê-los no container.

```xml
<ItemGroup>
  <None Update="Migrations/*.sql"
        CopyToOutputDirectory="PreserveNewest"
        CopyToPublishDirectory="PreserveNewest" />
</ItemGroup>
```

Substitua o conteúdo de `src/MyMeetings.DatabaseMigrator/Program.cs`.

```csharp
using DbUp;
using Npgsql;

var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__MyMeetings");
if (string.IsNullOrWhiteSpace(connectionString))
{
    Console.Error.WriteLine("Defina ConnectionStrings__MyMeetings para o migrador.");
    return 1;
}

var scriptsPath = Path.Combine(AppContext.BaseDirectory, "Migrations");
if (!Directory.Exists(scriptsPath) || !Directory.EnumerateFiles(scriptsPath, "*.sql").Any())
{
    Console.Error.WriteLine("Nenhum script de migration foi encontrado.");
    return 1;
}

using (var connection = new NpgsqlConnection(connectionString))
{
    connection.Open();
    using var command = new NpgsqlCommand("CREATE SCHEMA IF NOT EXISTS app", connection);
    command.ExecuteNonQuery();
}

var result = DeployChanges.To
    .PostgresqlDatabase(connectionString)
    .WithScriptsFromFileSystem(scriptsPath)
    .JournalToPostgresqlTable("app", "migrationsjournal")
    .WithTransactionPerScript()
    .LogToConsole()
    .Build()
    .PerformUpgrade();

if (!result.Successful)
{
    Console.Error.WriteLine("O DbUp não concluiu a atualização do banco.");
    return 1;
}

return 0;
```

O migrador prepara `app` para hospedar o journal. No primeiro uso, o DbUp executa `001_create_module_schemas.sql` em uma transação e registra a aplicação do script. Ao repetir o job, o mesmo nome consta no journal, e o DbUp pula o arquivo. A partir do momento em que uma migration foi aplicada, uma mudança de estrutura ganha um novo arquivo numerado. Assim um banco que já aplicou `001` recebe as mesmas mudanças que um banco vazio. [Journal do DbUp](https://dbup.readthedocs.io/en/latest/more-info/journaling/) · [Transações no DbUp](https://dbup.readthedocs.io/en/latest/more-info/transactions/)

## 3. Faça a API dizer quando pode trabalhar

Substitua `src/MyMeetings.Api/Program.cs`. `/health/live` indica que o processo HTTP responde. `/health/ready` inclui uma consulta ao PostgreSQL para conferir se os schemas desta etapa existem.

```csharp
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using MyMeetings.Api;
using Npgsql;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("MyMeetings")
    ?? throw new InvalidOperationException("Defina a conexão MyMeetings.");

builder.Services.AddSingleton(_ => NpgsqlDataSource.Create(connectionString));
builder.Services.AddHealthChecks()
    .AddCheck<DatabaseReadinessCheck>("database", timeout: TimeSpan.FromSeconds(3));

var app = builder.Build();

app.MapHealthChecks("/health/live", new HealthCheckOptions
{
    Predicate = _ => false,
});
app.MapHealthChecks("/health/ready");

app.Run();
```

Crie `src/MyMeetings.Api/DatabaseReadinessCheck.cs`.

```csharp
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Npgsql;

namespace MyMeetings.Api;

internal sealed class DatabaseReadinessCheck(NpgsqlDataSource dataSource) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        await using var command = dataSource.CreateCommand("""
            SELECT to_regnamespace('meetings') IS NOT NULL
               AND to_regnamespace('administration') IS NOT NULL
            """);

        return await command.ExecuteScalarAsync(cancellationToken) is true
            ? HealthCheckResult.Healthy()
            : HealthCheckResult.Unhealthy("Os schemas iniciais ainda não estão disponíveis.");
    }
}
```

O `NpgsqlDataSource` gerencia o pool de conexões. A consulta usa uma conexão pelo tempo da operação. O health check recebe um token de cancelamento para que o timeout do ASP.NET Core possa interromper a espera. Quando a consulta falha ou devolve falso, o endpoint de prontidão responde `503`. O teste de vida continua respondendo enquanto o processo HTTP estiver disponível. [Health checks no ASP.NET Core](https://learn.microsoft.com/aspnet/core/host-and-deploy/health-checks?view=aspnetcore-10.0) · [Uso do NpgsqlDataSource](https://www.npgsql.org/doc/basic-usage.html)

## 4. Monte o ambiente no Docker

Crie `Dockerfile` na raiz. O estágio com o SDK restaura os pacotes e publica os dois programas em Release. Cada estágio final carrega o runtime adequado ao seu executável. O container da API recebe ASP.NET Core. O do migrador recebe o runtime .NET da aplicação de console.

```dockerfile
FROM mcr.microsoft.com/dotnet/sdk:10.0.405 AS build
WORKDIR /src

COPY global.json MyMeetings.slnx ./
COPY src/MyMeetings.Api/MyMeetings.Api.csproj src/MyMeetings.Api/
COPY src/MyMeetings.DatabaseMigrator/MyMeetings.DatabaseMigrator.csproj src/MyMeetings.DatabaseMigrator/
RUN dotnet restore MyMeetings.slnx -p:NuGetAuditMode=all

COPY src/ ./src/
RUN dotnet publish src/MyMeetings.Api --configuration Release --no-restore --output /out/api
RUN dotnet publish src/MyMeetings.DatabaseMigrator --configuration Release --no-restore --output /out/migrator

FROM mcr.microsoft.com/dotnet/runtime:10.0.16 AS migrator
WORKDIR /app
COPY --from=build /out/migrator/ ./
USER $APP_UID
ENTRYPOINT ["dotnet", "MyMeetings.DatabaseMigrator.dll"]

FROM mcr.microsoft.com/dotnet/aspnet:10.0.16 AS api
WORKDIR /app
COPY --from=build /out/api/ ./
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["dotnet", "MyMeetings.Api.dll"]
```

Crie `compose.yaml` na raiz.

```yaml
name: mymeetings-livro

x-database-connection: &database-connection "Host=postgres;Database=mymeetings;Username=mymeetings;Password=${MYMEETINGS_DB_PASSWORD:?Configure a senha no .env};GSS Encryption Mode=Disable"

services:
  postgres:
    image: postgres:18.7
    environment:
      POSTGRES_DB: mymeetings
      POSTGRES_USER: mymeetings
      POSTGRES_PASSWORD: "${MYMEETINGS_DB_PASSWORD:?Configure a senha no .env}"
    volumes:
      - postgres-data:/var/lib/postgresql
    healthcheck:
      test: ["CMD-SHELL", "pg_isready -h 127.0.0.1 -U \"$${POSTGRES_USER}\" -d \"$${POSTGRES_DB}\""]
      interval: 2s
      timeout: 3s
      retries: 30

  migrator:
    build:
      context: .
      target: migrator
    environment:
      ConnectionStrings__MyMeetings: *database-connection
    depends_on:
      postgres:
        condition: service_healthy

  api:
    build:
      context: .
      target: api
    environment:
      ASPNETCORE_ENVIRONMENT: Production
      ConnectionStrings__MyMeetings: *database-connection
    ports:
      - "127.0.0.1:${MYMEETINGS_HTTP_PORT:-5084}:8080"
    depends_on:
      migrator:
        condition: service_completed_successfully

volumes:
  postgres-data:
```

O nome de serviço `postgres` resolve dentro da rede do Compose, por isso a string de conexão usa esse nome. O banco fica na rede interna e usa a senha do laboratório, com o modo GSS desativado nessa conexão. O único acesso publicado no host é a API em `127.0.0.1:5084`. O volume usa `/var/lib/postgresql`, o caminho de montagem da imagem oficial na versão 18. Os arquivos do banco ficam no volume quando os containers são removidos. [Imagem oficial do PostgreSQL](https://hub.docker.com/_/postgres#pgdata) · [Parâmetros de conexão do Npgsql](https://www.npgsql.org/doc/connection-string-parameters.html)

A visão C2 do autor mostra a API ao lado do banco. Em C4, essa caixa representa uma aplicação executável. No laboratório, a caixa da API corresponde ao serviço `api` do Compose, e a caixa de armazenamento usa PostgreSQL. O migrador aparece na topologia de execução porque prepara o ambiente, enquanto Meetings e Administration continuam dentro da caixa da API. [Visão C2 no projeto original](https://github.com/kgrzybek/modular-monolith-with-ddd/blob/91c8ef24b4cb6ef558c95d8267fa07d68c7059f8/README.md#302-c2-container)

A ordem de partida reflete três condições. Primeiro, `pg_isready` indica que o PostgreSQL aceita conexões. Depois, o migrador verifica a conexão e aplica o SQL. Por fim, o Compose inicia a API quando o migrador termina com código zero. A prontidão HTTP reavalia se a dependência da API está disponível após a subida. [Ordem de inicialização no Docker Compose](https://docs.docker.com/compose/how-tos/startup-order/)

## Um atalho que você consegue abrir e ler

Quando digitamos `docker compose up -d --build`, pedimos a construção das imagens e deixamos os serviços rodando em segundo plano. `docker compose down` encerra essa sessão e preserva os volumes nomeados. O cliente HTTP precisa alcançar a porta publicada em `127.0.0.1`. Por isso só ele compartilha a rede do host. Experimente cada ferramenta. Para sair do terminal interno, use `exit`.

```bash
# Encontros · exercício
docker run --rm -i --user "$(id -u):$(id -g)" -e HOME=/tmp -v "$PWD:/work" -w /work mcr.microsoft.com/dotnet/sdk:10.0.405 dotnet --version
docker run --rm -it --user "$(id -u):$(id -g)" -e HOME=/tmp -v "$PWD:/work" -w /work mcr.microsoft.com/dotnet/sdk:10.0.405 bash
docker run --rm --network host mcr.microsoft.com/dotnet/sdk:10.0.405 curl --version
docker compose up -d --build
docker compose down
```

Agora crie o arquivo `m` na raiz. `shift` remove a palavra que escolhe a ferramenta. `"$@"` encaminha os demais argumentos, inclusive quando um deles contém espaços. Isso permite usar `./m dotnet new`, `./m dotnet test` ou um comando que você acabou de descobrir. O terminal `./m shell` abre a mesma pasta. Uma edição em `/work` altera os seus arquivos. `./m hex` produz apenas um sufixo aleatório para separar ensaios.

```bash
#!/usr/bin/env bash
# Encontros · m
set -euo pipefail
cd "$(dirname "$0")"
source scripts/local-key.sh
sdk=mcr.microsoft.com/dotnet/sdk:10.0.405
work=(docker run --rm -i --user "$(id -u):$(id -g)" -e HOME=/tmp -v "$PWD:/work" -w /work)
command=${1:-help}
if (( $# )); then shift; fi
case "$command" in
  setup)
    install_key .env 24 MYMEETINGS_DB_PASSWORD=
    (unset MYMEETINGS_DB_PASSWORD; docker compose --env-file .env -f compose.yaml config --quiet) ;;
  hex) random_hex "${1:-5}" ;;
  dotnet) "${work[@]}" "$sdk" dotnet "$@" ;;
  shell) "${work[@]}" -t "$sdk" bash ;;
  up) docker compose up -d --build "$@" ;;
  down) docker compose down "$@" ;;
  curl) "${work[@]}" --network host "$sdk" curl "$@" ;;
  *) echo "Uso: ./m setup | hex | dotnet | shell | up | down | curl (veja os outros comandos no arquivo m)" >&2; exit 2 ;;
esac
```

```bash
# Encontros · exercício
chmod +x m
./m setup
./m dotnet sln MyMeetings.slnx list
```

Procure os dois projetos na lista. Se faltou um, volte ao `dotnet sln ... add`. O migrador pode funcionar sozinho mesmo que não faça parte da solução.

## Exercícios

### Exercício 1 · Do banco vazio à API em Release

Execute os comandos na raiz de `mymeetings-livro`. Mantenha o mesmo terminal para os exercícios seguintes.

```bash
export BASE_URL="http://127.0.0.1:${MYMEETINGS_HTTP_PORT:-5084}"

docker compose up -d --build
docker compose ps -a
docker compose logs migrator

./m curl -fsS --retry 12 --retry-all-errors --retry-delay 1 --max-time 5 "$BASE_URL/health/live"
printf '\n'
./m curl -fsS --retry 12 --retry-all-errors --retry-delay 1 --max-time 5 "$BASE_URL/health/ready"
printf '\n'
docker compose exec -T api dotnet --list-runtimes
```

Espere `Healthy` nos dois endpoints e `Microsoft.AspNetCore.App 10.0.16` na imagem da API. O migrador aparece como `Exited (0)`. Esse processo tem uma tarefa finita, e seu código de saída confirma que a preparação terminou.

### Exercício 2 · Prove que repetir o job preserva o histórico

O helper abaixo executa `psql` dentro do container. Compare a linha do journal antes e depois da segunda execução.

```bash
query_db() {
  docker compose exec -T postgres sh -ec '
    exec psql -X -v ON_ERROR_STOP=1 -U "$POSTGRES_USER" -d "$POSTGRES_DB" "$@"
  ' psql "$@"
}

query_db -c 'SHOW server_version;'
query_db -c "SELECT schema_name FROM information_schema.schemata
             WHERE schema_name IN ('app', 'meetings', 'administration')
             ORDER BY schema_name;"

ANTES="$(query_db -Atc 'SELECT scriptname, applied FROM app.migrationsjournal;')"
docker compose run --rm --no-deps migrator
DEPOIS="$(query_db -Atc 'SELECT scriptname, applied FROM app.migrationsjournal;')"
(
  set -e
  trap 'echo "Confira o banco e o histórico de migrações." >&2' ERR
  test -n "$ANTES"
  test "$(query_db -Atc 'SELECT count(*) FROM app.migrationsjournal;')" = 1
  test "$ANTES" = "$DEPOIS"
  printf '%s\n' "$DEPOIS"
)
```

Os parênteses abrem outro Bash para a conferência. Nele, `set -e` interrompe a sequência na primeira comparação que falha e `trap` mostra uma pista. Cole os blocos um de cada vez. Se aparecer um erro, pare, reveja as consultas e corrija a causa antes de avançar. As variáveis definidas fora dos parênteses ficam disponíveis no seu terminal.

Espere PostgreSQL `18.7`, três schemas e uma linha para `001_create_module_schemas.sql`, com a data original de aplicação. Pense em outro desenvolvedor que já tem a migration `001` registrada no ambiente dele. Qual arquivo você criaria para acrescentar a tabela de propostas? A próxima migration, `002`, descreve o avanço que o DbUp ainda precisa aplicar.

## Um site pode responder e ainda não conseguir trabalhar

Antes de desligar o banco, rascunhe três linhas. Na primeira, anote o que espera de `/health/live` e `/health/ready` com tudo funcionando. Na segunda, deixe só o programa no ar. Na terceira, imagine que o banco voltou e já aceita consultas.

Se você escreveu duas falhas na segunda linha, releia o que cada rota executa. A primeira pergunta se o processo responde. A outra precisa de uma conversa com o PostgreSQL. Espere `200 e 200`, depois `200 e 503` e, após a recuperação, `200 e 200`. O serviço que distribui os pedidos pode tirar uma instância do atendimento sem reiniciá-la a cada falha do banco. Um reinício da API por si só não faria o banco voltar.

Mesmo duas respostas positivas deixariam a pergunta de Rui em aberto. Por enquanto só existe a base do programa. Para confirmar que uma proposta foi publicada, teremos de localizar a proposta certa.

### Exercício 3 · Distinga prontidão de vida

Este teste interrompe o PostgreSQL local e o reinicia no fim. Rode-o no ambiente de exercício.

```bash
(
  set -e
  trap 'echo "Resposta inesperada. Confira os dois estados de saúde." >&2' ERR
  trap 'docker compose start postgres >/dev/null' EXIT
  docker compose stop postgres

  test "$(./m curl -fsS "$BASE_URL/health/live")" = Healthy
  test "$(./m curl -sS -o /dev/null -w '%{http_code}' --max-time 8 "$BASE_URL/health/ready")" = 503

  docker compose start postgres
  trap - EXIT
  ./m curl -fsS --retry 12 --retry-all-errors --retry-delay 1 --max-time 5 "$BASE_URL/health/ready"
  printf '\n'
  test "$(query_db -Atc 'SELECT scriptname, applied FROM app.migrationsjournal;')" = "$DEPOIS"
)
```

Durante a falha, o processo HTTP continua disponível e a prontidão indica que o banco está indisponível. Depois da recuperação, o journal contém a linha original. Na proposta de Lia, haverá uma pergunta parecida. Se Meetings gravou a proposta e a moderação está indisponível, qual estado o sistema pode informar ao membro? Registre sua resposta e indique no quadro da figura 1 qual fato já ocorreu.

Ao terminar, use `docker compose down` para encerrar o ambiente e guarde a pasta do projeto para o [próximo capítulo](02%20-%20Modele%20a%20proposta%20com%20Event%20Storming.md).
