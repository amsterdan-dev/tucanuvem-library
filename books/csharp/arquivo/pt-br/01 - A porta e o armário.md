# 1. A porta e o armário

Bia entrou com a própria conta. Recebeu de Ana um endereço que termina em `/documentos/1` e conseguiu ler a ata de uma escola. Bia administra a oficina. A escola pertence a outra organização.

Na reunião alguém propõe exigir uma segunda etapa de login. Antes de concordar, complete a frase. **Mesmo se tivéssemos certeza absoluta de que a pessoa é Bia, ainda precisaríamos saber...**

Guarde sua resposta. Primeiro vamos construir uma API que saiba recusar uma chamada sem identidade. Em seguida abriremos o armário certo para cada pessoa.

## Uma bancada que cabe numa pasta

Use um editor, Bash e Docker com Compose para containers Linux. Comece com uma pasta vazia. Crie as subpastas pelo editor. Vamos separar os fontes, que ficam com você, do SDK e dos clientes, que rodam no serviço `dev`. Na primeira execução o Docker precisa baixar imagens e pacotes.

**Arquivo `.gitignore`**

```text
.env
bin/
obj/
*.log
TestResults/
etapas/
__pycache__/
```

**Arquivo `.gitattributes`**

```text
m text eol=lf
scripts/*.sh text eol=lf
```

**Arquivo `global.json`**

```json
{
  "sdk": { "version": "10.0.405", "rollForward": "disable" },
  "test": { "runner": "Microsoft.Testing.Platform" }
}
```

O SDK escolhido precisa coincidir com o da imagem. O bloco `test` habilita a Microsoft.Testing.Platform. Isso explica o `--project` dos comandos de testes. Se vier de outro projeto, confira o arquivo antes de copiar opções de execução.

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

O volume `/state` guarda o perfil. O diretório do estudante nasce com permissões restritas. O shell repassa os argumentos ao programa solicitado. O comando de espera mantém a bancada disponível entre duas visitas. Curl conversa por HTTP, jq lê JSON e Python será útil nas provas da edição.

**Arquivo `compose.yaml`**

```yaml
name: arquivo
services:
  dev:
    build: ./dev
    init: true
    user: "${DEV_UID:-1000}:${DEV_GID:-1000}"
    environment:
      ASPNETCORE_ENVIRONMENT: Development
    volumes:
      - .:/work
      - perfil:/state
    ports:
      - "127.0.0.1:${ARQ_PORT:-5509}:5509"
volumes:
  perfil:
```

O primeiro volume reflete os arquivos do editor em `/work`. O segundo conserva o perfil entre partidas. A única porta acessível pelo computador fica no endereço de loopback. Se 5509 estiver ocupada, faça `export ARQ_PORT=5510` no terminal da máquina antes de subir. Dentro de `dev` o endereço continua igual.

```bash
# Máquina, na pasta nova
printf 'DEV_UID=%s\nDEV_GID=%s\n' "$(id -u)" "$(id -g)" > .env
docker compose up -d --build --wait
docker compose exec dev dotnet --version
docker compose exec dev bash
```

Crie `.env` apenas uma vez. Os números alinham as permissões de escrita com as do usuário do computador. `--build` prepara a imagem, `-d` deixa o serviço em segundo plano e `--wait` espera a partida. Espere `10.0.405` e um prompt dentro de `/work`.

```bash
# dev
pwd
dotnet new console --dry-run -o "pasta de teste"
exit
```

O ensaio mostra o que o SDK criaria sem escrever outro projeto. Vamos criar explicitamente a aplicação web e o executável de testes. A solução ajuda o servidor de testes a localizar os fontes.

**Arquivo `src/Arquivo/Arquivo.csproj`**

```xml
<Project Sdk="Microsoft.NET.Sdk.Web">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>
</Project>
```

**Arquivo `tests/Checks/Checks.csproj`**

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net10.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <UseMicrosoftTestingPlatformRunner>true</UseMicrosoftTestingPlatformRunner>
  </PropertyGroup>
  <ItemGroup>
    <ProjectReference Include="../../src/Arquivo/Arquivo.csproj" />
    <PackageReference Include="xunit.v3" Version="4.0.4" />
    <PackageReference Include="Microsoft.AspNetCore.Mvc.Testing" Version="10.0.16" />
  </ItemGroup>
</Project>
```

**Arquivo `Arquivo.slnx`**

```xml
<Solution>
  <Project Path="src/Arquivo/Arquivo.csproj" />
  <Project Path="tests/Checks/Checks.csproj" />
</Solution>
```

## Uma decisão que vale para a próxima rota

`/pronto` informa que o processo atende. `/eu` depende de uma sessão. Se alguém se esquecer de classificar uma nova rota, qual dessas duas decisões você prefere herdar?

**Arquivo `src/Arquivo/Program.cs`**

```csharp
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddAuthentication(IdentityConstants.ApplicationScheme)
    .AddCookie(IdentityConstants.ApplicationScheme);
builder.Services.ConfigureApplicationCookie(o =>
{
    o.Cookie.Name = "__Host-Arquivo";
    o.Cookie.Path = "/";
    o.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    o.Cookie.HttpOnly = true;
    o.Cookie.SameSite = SameSiteMode.Strict;
    o.ExpireTimeSpan = TimeSpan.FromMinutes(20);
    o.SlidingExpiration = false;
    o.Events.OnRedirectToLogin = ctx =>
    {
        ctx.Response.StatusCode = 401;
        return Task.CompletedTask;
    };
    o.Events.OnRedirectToAccessDenied = ctx =>
    {
        ctx.Response.StatusCode = 403;
        return Task.CompletedTask;
    };
});
builder.Services.AddAuthorization(options =>
    options.FallbackPolicy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser().Build());

var app = builder.Build();
app.Use(async (ctx, next) =>
{
    ctx.Response.Headers.CacheControl = "no-store";
    await next();
});
app.UseAuthentication();
app.UseAuthorization();
app.MapGet("/pronto", () => Results.Ok(new { service = "arquivo" })).AllowAnonymous();
app.MapGet("/eu", () => Results.Ok(new { authenticated = true }));
app.Run();

public partial class Program;
```

A política de reserva exige uma identidade quando a rota não declara outra política. Abrimos uma exceção explícita para a prontidão. `UseAuthentication` procura um tíquete reconhecido e monta a identidade da requisição. `UseAuthorization` avalia a política antes de entrar no manipulador. A ordem importa.

Reservamos o nome do esquema de aplicação do Identity. O prefixo `__Host-` pede um cookie seguro, sem domínio explícito e com caminho raiz. `HttpOnly` limita a leitura por scripts e `SameSite=Strict` restringe o envio entre sites. A validade de vinte minutos é absoluta nesta configuração. Vamos responder por status porque o cliente da API precisa distinguir o desafio de autenticação da recusa de uma ação. Consulte o [comportamento de cookies em APIs no ASP.NET Core 10](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/api-endpoint-auth?view=aspnetcore-10.0).

## Observe a primeira resposta

**Arquivo `tests/Checks/BoundaryTests.cs`**

```csharp
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

public class BoundaryTests
{
    [Theory]
    [InlineData("/pronto", 200)]
    [InlineData("/eu", 401)]
    public async Task PortaDeEntrada(string path, int status)
    {
        await using var app = new WebApplicationFactory<Program>();
        using var http = app.CreateClient(new()
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = false
        });
        using var result = await http.GetAsync(path, TestContext.Current.CancellationToken);
        Assert.Equal(status, (int)result.StatusCode);
        Assert.True(result.Headers.CacheControl?.NoStore);
        Assert.Null(result.Headers.Location);
    }
}
```

O cliente em memória usa um endereço HTTPS para reproduzir o contexto seguro. Desligamos o seguimento de redirecionamentos. Se a API oferecesse uma página de login, queremos ver a primeira resposta. O teste também confere a orientação para não armazenar a resposta em cache.

```bash
# Máquina, terminal A
docker compose exec dev dotnet build tests/Checks -warnaserror
docker compose exec dev dotnet test --project tests/Checks --no-build
docker compose exec dev dotnet test --project tests/Checks --filter-class BoundaryTests --minimum-expected-tests 1
docker compose exec dev dotnet run --project src/Arquivo --no-launch-profile -- --urls http://0.0.0.0:5509
```

Espere duas aprovações. `--no-build` reutiliza a compilação recém-feita. O filtro exige pelo menos um teste, assim um erro de digitação não produz uma falsa aprovação. Após o segundo `--`, os argumentos chegam à aplicação. A escuta HTTP desta bancada serve para sondagens sem credenciais.

```bash
# Máquina, terminal B
docker compose exec dev curl -i http://127.0.0.1:5509/pronto
docker compose exec dev curl -i http://127.0.0.1:5509/eu
```

Procure 200 e 401. Interrompa A com Ctrl+C. Experimente a recarga, altere `arquivo` para `arquivo-teste` na resposta de prontidão e consulte B novamente. Restaure o valor e pare a execução. Se não enxergar a mudança, confira se salvou na pasta montada e se o observador anunciou a compilação.

```bash
# Máquina, A
docker compose exec dev dotnet watch --project src/Arquivo run --no-launch-profile -- --urls http://0.0.0.0:5509
```

```bash
# Máquina, depois de parar A
docker compose down
```

## Guarde a repetição e preserve o acesso ao SDK

Crie o arquivo `m` sem extensão. `fixed` recusa opções nas tarefas de formato fechado. A expansão `"$@"` mantém cada argumento no lugar, inclusive uma pasta com espaços. O atalho para `dotnet` deixa você experimentar outros comandos da documentação. Em uma execução sem terminal interativo, `-T` permite redirecionar entrada e saída.

**Arquivo `m`**

```bash
#!/bin/sh
set -eu
CDPATH= cd "$(dirname "$0")"

dev() {
    if [ -t 0 ] && [ -t 1 ]; then
        docker compose exec dev "$@"
    else
        docker compose exec -T dev "$@"
    fi
}

fixed() {
    [ "$#" -eq 0 ] || { echo 'Consulte ./m help' >&2; exit 2; }
}

command=${1:-help}
if [ "$#" -gt 0 ]; then shift; fi
case "$command" in
    up) fixed "$@"
        if [ ! -f .env ]; then
            (set -C; printf 'DEV_UID=%s\nDEV_GID=%s\n' "$(id -u)" "$(id -g)" > .env)
        fi
        docker compose up -d --build --wait ;;
    down) fixed "$@"; docker compose down ;;
    shell) fixed "$@"; dev bash ;;
    dotnet) dev dotnet "$@" ;;
    build) dev dotnet build tests/Checks "$@" ;;
    test) dev dotnet test --project tests/Checks "$@" ;;
    only)
        [ "$#" -eq 1 ] || { echo 'Informe uma classe de teste' >&2; exit 2; }
        dev dotnet test --project tests/Checks --filter-class "$1" --minimum-expected-tests 1 ;;
    watch) fixed "$@"; dev dotnet watch --project src/Arquivo run --no-launch-profile -- --urls http://0.0.0.0:5509 ;;
    run) fixed "$@"; dev dotnet run --project src/Arquivo --no-launch-profile -- --urls http://0.0.0.0:5509 ;;
    help|-h|--help)
        cat <<'HELP'
Uso: ./m comando [argumentos]
  up | down | shell   Iniciar, parar ou abrir a bancada
  dotnet [opções]     Acessar a CLI do SDK
  build [opções]      Compilar API e testes
  test [opções]       Executar a suíte em dev
  only Classe         Executar uma classe e exigir pelo menos um teste
  watch               Acompanhar alterações da API
  run                 Iniciar a API na porta interna 5509
HELP
        ;;
    *) echo "Comando desconhecido. Consulte ./m help" >&2; exit 2 ;;
esac
```

```bash
# Máquina
chmod +x m
./m up
./m help
./m dotnet new console --dry-run -o "pasta de teste"
./m build -warnaserror
./m only BoundaryTests
./m test
```

Em `./m shell` você já está no container e pode escrever `dotnet test --project tests/Checks`. Na máquina a mesma operação é `./m dotnet test --project tests/Checks` ou `./m test`. Use `./m run` para uma partida simples e `./m watch` para observar alterações. `./m down` preserva o volume de perfil. Retome com `./m up` e deixe a bancada ligada durante os próximos capítulos.

## Exercício · Uma nova rota

Em uma cópia, retire `AllowAnonymous()` de `/pronto`, mantendo a chamada a `MapGet`. Rode `./m only BoundaryTests`. Depois restaure o arquivo. O que muda na resposta à reunião?

**Resposta comentada.** A prontidão passa a exigir identidade. Esse padrão protege uma rota esquecida. Ainda falta decidir se a pessoa autenticada pode executar aquela operação sobre aquele documento. Exigir outro fator de Bia melhora a confiança na identidade e deixa em aberto o acesso à escola.

**A seguir** · [A primeira sessão de Ana](02%20-%20A%20primeira%20sess%C3%A3o%20de%20Ana.md)
