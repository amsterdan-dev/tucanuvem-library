# 1. A loja que a média escondeu

Na segunda-feira, às 9h12, Bia recebe uma mensagem da segunda loja. “Quando abro a vitrine, os produtos demoram mais de um segundo para aparecer.” O painel da equipe mostra uma média abaixo de 150 ms. A primeira loja diz que está tudo bem.

Você começou o plantão agora. Qual mudança faria primeiro?

Guarde sua hipótese. Antes de acelerar a vitrine, precisamos reconhecer uma resposta correta. Uma API que devolve a lista vazia em cinco milissegundos pode deixar o gráfico verde e a loja sem vendas.

## Prepare uma bancada que possa ser refeita

Abra uma pasta vazia chamada `vitrine` no editor. Use Bash como usuário comum e Docker com Compose para contêineres Linux. O primeiro download de imagens e pacotes requer internet. Você pode acompanhar tudo sem instalar .NET, PostgreSQL, Redis ou k6 no computador.

Crie as subpastas conforme os caminhos. Salve os arquivos em UTF-8 com final de linha LF. Vamos separar código de estado local. Credenciais da bancada, resultados gerados e cópias de banco ficam fora do Git.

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

**Arquivo `.gitattributes`**

```text
m text eol=lf
scripts/*.sh text eol=lf
```

Fixe o SDK e escolha o executor de testes. `global.json` impede que uma troca silenciosa de SDK altere os comandos da aula.

**Arquivo `global.json`**

```json
{
  "sdk": { "version": "10.0.405", "rollForward": "disable" },
  "test": { "runner": "Microsoft.Testing.Platform" }
}
```

A imagem inclui `curl` para conversar com a API, `jq` para inspecionar JSON e Python para a conferência editorial. O diretório `/state` permite que cada usuário crie sua pasta. `ENTRYPOINT` prepara o diretório privado e executa o comando recebido. O processo `sleep` mantém a bancada disponível para novas sessões.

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

Monte os arquivos do editor em `/work` e o volume nomeado `perfil` em `/state`. Assim o SDK enxerga cada edição e reaproveita os pacotes ao recriar o serviço. A porta 5590 ficará acessível pelo loopback da máquina quando iniciarmos o servidor.

**Arquivo `compose.yaml`**

```yaml
name: vitrine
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
      - "127.0.0.1:${VITRINE_PORT:-5590}:5590"
volumes:
  perfil:
```

Escolha um nome de projeto e uma porta livres. Repita os dois `export` nas sessões seguintes. Se houver conflito, troque `VITRINE_PORT` e repita o `up`. A porta interna permanece 5590. Na pasta vazia, crie o `.env` uma única vez com seus IDs de usuário e grupo. Isso evita que o SDK grave arquivos como root no Linux.

```bash
# Máquina
export COMPOSE_PROJECT_NAME=vitrine-estudo
export VITRINE_PORT=5590
printf 'DEV_UID=%s\nDEV_GID=%s\n' "$(id -u)" "$(id -g)" > .env
docker compose up -d --build --wait
docker compose exec dev dotnet --version
docker compose exec dev bash
```

`--build` prepara a imagem, `-d` libera o terminal e `--wait` aguarda o serviço. Confira `10.0.405` e experimente a CLI dentro do contêiner.

```bash
# dev
pwd
id -u
dotnet new classlib --dry-run -o "minha vitrine"
exit
```

Espere `/work`, um ID diferente de zero e a prévia de uma biblioteca. `--dry-run` mantém a pasta intacta.

## Cinco preços em ordem

Vamos modelar a primeira página da busca. Cada loja oferece cinco itens em ordem de código. Na primeira, o item 1 custa 1.001 centavos. Na segunda, 2.001. Um preço da loja errada deve reprovar a entrega, mesmo com HTTP 200.

Crie uma aplicação web, o projeto xUnit e a solução que permite localizar o projeto web durante os testes.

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

**Arquivo `Vitrine.slnx`**

```xml
<Solution>
  <Project Path="src/Api/Api.csproj" />
  <Project Path="tests/Checks/Checks.csproj" />
</Solution>
```

`IBusca` recebe a loja e um token de cancelamento. Começamos com uma amostra previsível que irá servir de referência para a consulta no banco. O endpoint aceita apenas os códigos 1 e 2.

**Arquivo `src/Api/Busca.cs`**

```csharp
public sealed record Item(int Codigo, int Centavos);

public interface IBusca
{
    Task<Item[]> Ler(int loja, CancellationToken ct);
}

public sealed class Amostra : IBusca
{
    public Task<Item[]> Ler(int loja, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        return Task.FromResult(Enumerable.Range(1, 5)
            .Select(i => new Item(i, 1000 * loja + i)).ToArray());
    }
}
```

**Arquivo `src/Api/Program.cs`**

```csharp
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton<IBusca, Amostra>();
var app = builder.Build();

app.MapGet("/busca/{loja:int}", async (int loja, IBusca busca, CancellationToken ct) =>
{
    if (loja is not (1 or 2)) return Results.BadRequest();
    var itens = await busca.Ler(loja, ct);
    return Results.Ok(itens);
});

app.Run();
public partial class Program;
```

`WebApplicationFactory` inicia a aplicação em memória e envia requisições pelo pipeline do ASP.NET Core. Os testes atravessam a rota e a serialização. Mediremos o tempo de rede com outra ferramenta.

**Arquivo `tests/Checks/BuscaTests.cs`**

```csharp
using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

public class BuscaTests
{
    [Theory]
    [InlineData(1, 1001)]
    [InlineData(2, 2001)]
    public async Task CincoNaOrdem(int loja, int primeiro)
    {
        using var servidor = new WebApplicationFactory<Program>();
        using var http = servidor.CreateClient();
        var itens = await http.GetFromJsonAsync<Item[]>($"/busca/{loja}",
            TestContext.Current.CancellationToken);
        Assert.Equal(5, itens!.Length);
        for (int i = 0; i < 5; i++)
            Assert.Equal(new Item(i + 1, primeiro + i), itens[i]);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(3)]
    public async Task RecusaLoja(int loja)
    {
        using var servidor = new WebApplicationFactory<Program>();
        using var http = servidor.CreateClient();
        using var resposta = await http.GetAsync($"/busca/{loja}", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
    }
}
```

## Faça a primeira conferência sem atalhos

Compile os testes com suas referências. `-warnaserror` torna os avisos de compilação impeditivos. `--no-build` aproveita o resultado. Exigimos um mínimo de casos para detectar filtros vazios.

```bash
# Máquina
docker compose exec dev dotnet build tests/Checks -warnaserror
docker compose exec dev dotnet test --project tests/Checks --no-build --minimum-expected-tests 4
docker compose exec dev dotnet test --project tests/Checks --filter-class BuscaTests --minimum-expected-tests 1
docker compose down
```

Espere quatro aprovações. `down` encerra os serviços e conserva o volume. Se o compilador não localizar `Checks`, confira a capitalização dos nomes e a posição da pasta no editor.

## Diminua a digitação

Crie o script na raiz. Ele se move até a própria pasta e usa `shift` para retirar o nome da operação. `"$@"` conserva os argumentos separados, inclusive nomes com espaço. `-T` evita exigir um terminal interativo quando há redirecionamento. O código de saída permite detectar falhas também em automações.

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
./m help
./m up
./m dotnet new classlib --dry-run -o "minha vitrine"
./m build -warnaserror
./m only BuscaTests
./m test
./m only Ausente || echo "$?"
```

O último comando deve terminar com 8. Para seguir um exemplo da documentação que começa com `dotnet`, abra `./m shell` ou use `./m dotnet` na máquina. Para pausar e voltar, use `./m down` e `./m up` no mesmo projeto.

**Desafio.** Faça uma loja desconhecida receber `Results.Ok()`. Rode `./m only BuscaTests` e restaure a linha. Se precisar, use `./m test --filter-class BuscaTests --output Detailed` para localizar a comparação.

**Resposta comentada.** `RecusaLoja` espera 400. O status incorreto também afetaria uma medição que contasse qualquer sucesso como busca atendida. O contrato de uma resposta boa começa aqui.

**A seguir** · [2. Quanto atraso cabe no orçamento](02%20-%20Quanto%20atraso%20cabe%20no%20or%C3%A7amento.md)
