# 1. Dois guichês e uma poltrona

É a última sessão do curta de Lia. Há quatro cadeiras e dois guichês. No mesmo instante, duas pessoas apontam para o 3 no mapa. Você deixaria cada guichê decidir sozinho se ainda dá para vender?

Vamos fazer uma promessa pequena. Um pedido aceito devolve um recibo. Na próxima consulta, o 3 já saiu do mapa. Quem tentar reservá-lo de novo recebe uma recusa. Anote essa segunda frase. No capítulo 8 você vai precisar renegociá-la com Lia.

## Uma pasta, dois terminais

Comece numa pasta vazia chamada `ingressos`, aberta no editor e no Bash. Use um usuário comum, com acesso ao Docker e ao Compose v2 ou posterior. No Windows, uma opção é trabalhar no sistema de arquivos do WSL com integração do Docker. Salve com finais de linha LF. Todos os comandos de **Máquina** partem da raiz dessa pasta. Só o Docker precisa saber onde encontrar o SDK.

**Arquivo `.gitattributes`**

```text
m text eol=lf
scripts/*.sh text eol=lf
```

**Arquivo `.gitignore`**

```text
.env
bin/
obj/
*.log
TestResults/
etapas/
__pycache__/

*.dump
resultados/
```

Fixar o SDK torna visível uma eventual troca de versão. O executor de testes selecionado aqui entende os argumentos do Microsoft.Testing.Platform. O terminal dentro do contêiner precisa encontrar o mesmo `global.json` que o editor mostra.

**Arquivo `global.json`**

```json
{
  "sdk": { "version": "10.0.405", "rollForward": "disable" },
  "test": { "runner": "Microsoft.Testing.Platform" }
}
```

A imagem contém ferramentas de HTTP e JSON para os próximos experimentos. Python ficará disponível para reconstruir os capítulos. `init` ajuda a tratar os processos filhos. O sono infinito mantém a bancada aberta entre comandos. O processo que atende HTTP só vem depois.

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
RUN mkdir -m 1777 /work/TestResults
USER 1000:1000
ENTRYPOINT ["bash", "-c", "mkdir -p -m 700 \"$HOME\" && exec \"$@\"", "--"]
CMD ["sleep", "infinity"]
```

**Arquivo `compose.yaml`**

```yaml
name: ingressos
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
      - "127.0.0.1:${INGRESSOS_PORT:-5600}:5600"
volumes:
  perfil:
```

O diretório atual aparece em `/work`. O volume `perfil` conserva pacotes entre execuções. A porta 5600 só aceita conexões locais pelo mapeamento do Docker. Se estiver em uso, faça `export INGRESSOS_PORT=5604` nos terminais da máquina antes de subir. Dentro de `dev` continua valendo 5600.

```bash
# Máquina, uma vez na pasta nova
printf 'DEV_UID=%s\nDEV_GID=%s\n' "$(id -u)" "$(id -g)" > .env
docker compose up -d --build --wait
docker compose exec dev dotnet --version
docker compose exec dev bash
```

```bash
# dev
pwd
dotnet new classlib --dry-run -o "meu ingresso"
exit
```

Espere `10.0.405` e `/work`. O ensaio com `--dry-run` mostra o que o SDK criaria. As aspas mantêm o nome com espaço em um argumento. UID e GID alinham a propriedade dos arquivos no Linux. Preserve `.env` nas próximas etapas.

## O primeiro contrato

Crie a solução e os dois projetos pelo editor. O projeto de testes referencia a API. Assim, compilá-lo também compila o servidor. A solução na raiz serve de ponto de referência para localizar a aplicação nos testes.

**Arquivo `Ingressos.slnx`**

```xml
<Solution>
  <Project Path="src/Api/Api.csproj" />
  <Project Path="tests/Checks/Checks.csproj" />
</Solution>
```

**Arquivo `src/Api/Api.csproj`**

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
    <ProjectReference Include="../../src/Api/Api.csproj" />
    <PackageReference Include="xunit.v3" Version="4.0.4" />
    <PackageReference Include="Microsoft.AspNetCore.Mvc.Testing" Version="10.0.16" />
  </ItemGroup>
</Project>
```

Uma sessão tem um identificador e nasce implicitamente na versão zero. `Operacao` identifica a tentativa. `Esperada` informa qual versão o cliente viu. O pedido `(A, 3, 0)` significa “reserve o lugar 3 se a sessão continua como a encontrei”. Use letras só nos desenhos. No código, os identificadores são GUIDs.

**Arquivo `src/Api/Bilheteria.cs`**

```csharp
public record Pedido(Guid Operacao, int Lugar, int Esperada)
{
    public bool Valido => Operacao != Guid.Empty && Lugar is >= 1 and <= 4 && Esperada >= 0;
}
public record Recibo(Guid Operacao, int Versao);
public record Mapa(int Versao, int[] Livres);

public sealed class Bilheteria
{
    private readonly Dictionary<Guid, List<int>> vendas = [];

    public Mapa Ver(Guid id)
    {
        lock (vendas)
        {
            var lugares = vendas.GetValueOrDefault(id) ?? [];
            return new(lugares.Count, Enumerable.Range(1, 4).Except(lugares).ToArray());
        }
    }

    public Recibo? Executar(Guid id, Pedido pedido)
    {
        lock (vendas)
        {
            if (!vendas.TryGetValue(id, out var lugares)) vendas[id] = lugares = [];
            if (lugares.Count != pedido.Esperada || lugares.Contains(pedido.Lugar)) return null;
            lugares.Add(pedido.Lugar);
            return new(pedido.Operacao, lugares.Count);
        }
    }
}
```

Dentro do `lock`, ninguém intercala uma segunda decisão entre a conferência e a inclusão. É uma garantia limitada a esta instância. Um reinício apaga a lista e uma segunda instância teria outra lista. Vamos manter essas limitações visíveis até o capítulo 5.

**Arquivo `src/Api/Program.cs`**

```csharp
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton<Bilheteria>();
var app = builder.Build();

app.MapGet("/sessoes/{id:guid}", (Guid id, Bilheteria loja) => loja.Ver(id));
app.MapPost("/sessoes/{id:guid}/comandos", (Guid id, Pedido pedido, Bilheteria loja) =>
{
    if (id == Guid.Empty || !pedido.Valido) return Results.BadRequest();
    var recibo = loja.Executar(id, pedido);
    return recibo is null ? Results.Conflict() : Results.Ok(recibo);
});
app.Run();

public partial class Program;
```

`400` cobre um pedido inválido. `409` expressa conflito com o estado da sessão. Deixamos `Program` público para o [servidor de testes do ASP.NET Core](https://learn.microsoft.com/en-us/aspnet/core/test/integration-tests?view=aspnetcore-10.0). Ele exercita rota, JSON e respostas no processo de teste. A rede real entra no ensaio final.

**Arquivo `tests/Checks/BilheteriaTests.cs`**

```csharp
using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

public class BilheteriaTests
{
    [Fact]
    public async Task Estreia()
    {
        await using var app = new WebApplicationFactory<Program>();
        var ct = TestContext.Current.CancellationToken;
        using var http = app.CreateClient();
        string url = $"/sessoes/{Guid.NewGuid()}";
        var mapa = await http.GetFromJsonAsync<Mapa>(url, ct);
        Assert.Equal(0, mapa!.Versao);
        Assert.Equal([1, 2, 3, 4], mapa.Livres);

        var p = new Pedido(Guid.NewGuid(), 3, 0);
        var resposta = await http.PostAsJsonAsync(url + "/comandos", p, ct);
        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        Assert.Equal(new Recibo(p.Operacao, 1), await resposta.Content.ReadFromJsonAsync<Recibo>(ct));
        var depois = await http.GetFromJsonAsync<Mapa>(url, ct);
        Assert.Equal([1, 2, 4], depois!.Livres);
        var proximo = new Pedido(Guid.NewGuid(), 3, 1);
        Assert.Equal(HttpStatusCode.Conflict,
            (await http.PostAsJsonAsync(url + "/comandos", proximo, ct)).StatusCode);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(5, 0)]
    [InlineData(2, -1)]
    public async Task ForaDaSala(int lugar, int esperada)
    {
        await using var app = new WebApplicationFactory<Program>();
        var ct = TestContext.Current.CancellationToken;
        using var http = app.CreateClient();
        var resposta = await http.PostAsJsonAsync($"/sessoes/{Guid.NewGuid()}/comandos",
            new Pedido(Guid.NewGuid(), lugar, esperada), ct);
        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
    }
}
```

```bash
# Máquina
docker compose exec dev dotnet build tests/Checks -warnaserror
docker compose exec dev dotnet test --project tests/Checks --no-build --minimum-expected-tests 4
docker compose exec dev dotnet test --project tests/Checks --filter-class BilheteriaTests --minimum-expected-tests 1
docker compose down
```

São quatro casos. Um percorre a reserva inteira e três exercitam limites. `--no-build` usa o binário recém-compilado. Depois de editar, compile de novo ou retire essa opção. `down` preserva volumes nomeados.

## Agora vale encurtar

Crie o arquivo `m`. Leia primeiro a linha `dev dotnet "$@"`. O shell encaminha cada argumento intacto, inclusive nomes com espaço. `-T` permite usar entrada redirecionada sem exigir um terminal interativo. Quem quiser explorar a CLI pode usar `./m dotnet` ou abrir um shell.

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
    help|-h|--help)
        cat <<'HELP'
Uso: ./m comando [argumentos]
  up | down | shell   Iniciar, parar ou abrir a bancada
  dotnet [opções]     Acessar a CLI do SDK
  build [opções]      Compilar API e testes
  test [opções]       Executar a suíte em dev
  only Classe         Executar uma classe e exigir pelo menos um teste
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
./m dotnet new classlib --dry-run -o "meu ingresso"
./m shell
```

```bash
# dev
pwd
dotnet --version
exit
```

```bash
# Máquina
./m build -warnaserror
./m only BilheteriaTests
./m test
./m only Ausente
```

O último comando deve falhar com código 8. Exigimos pelo menos um teste para impedir que um erro de digitação passe por sucesso.

**Experimente.** Troque o retorno `BadRequest` por `Ok` e execute `./m test`. As três entradas inválidas agora recebem 200. Restaure a linha e observe quatro aprovações. A seguir vamos discutir uma recusa bem mais difícil de explicar a quem está na fila.

**A seguir** · [2. O lugar 2 continua livre](02%20-%20O%20lugar%202%20continua%20livre.md)
