# 1. Dois pedidos para a mesma corrida

Lia chega à loja mais cedo e paga o táxi do próprio bolso. No intervalo, abre a despesa 41 no celular, toca em “Pedir reembolso” e espera. O elevador fecha. O sinal cai. Ela toca de novo.

— Entrou? — pergunta a Paulo, do financeiro.

— Recebi o seu pedido. Só não sei qual dos dois.

Antes de decidir quantos projetos criar, escreva o que Paulo precisa enxergar. A corrida aprovada vale 4.280 centavos. Duas tentativas para a mesma despesa devem deixar um lançamento. Na segunda tentativa, a resposta precisa avisar que aquela despesa já entrou. Chamaremos essa resposta de conflito. Um número desconhecido deixa a conta como estava.

## Monte a bancada

Salve os arquivos em UTF-8 com finais de linha LF. A primeira dupla separa artefatos de trabalho e protege os scripts ao versionar. O SDK fica preso à versão da imagem e usa a Microsoft.Testing.Platform.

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

**Arquivo `compose.yaml`**

```yaml
name: reembolsos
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
      - "127.0.0.1:${REEMBOLSOS_PORT:-5570}:5570"
volumes:
  perfil:
```

O serviço `dev` mantém a pasta do editor montada em `/work`. O volume `perfil` guarda o cache em `/state`. O diretório pessoal nasce com o usuário do processo. O SDK observará os arquivos por consultas periódicas para perceber as edições pelo volume. A imagem traz curl e jq para conferir HTTP e Python para reconstruir as aulas.

Na máquina só publicamos a porta no endereço local. Se 5570 já estiver ocupada, faça `export REEMBOLSOS_PORT=5571` antes da partida. Para trabalhar com cópias simultâneas, dê a cada uma também um nome distinto com `export COMPOSE_PROJECT_NAME=reembolsos-lia`, por exemplo. Repita essas escolhas nos dois terminais.

```bash
# Máquina
printf 'DEV_UID=%s\nDEV_GID=%s\n' "$(id -u)" "$(id -g)" > .env
docker compose up -d --build --wait
docker compose exec dev dotnet --version
docker compose exec dev bash
```

Use a primeira linha para criar um `.env` novo. Os IDs ajudam a conservar a propriedade dos arquivos gerados no Linux. `--build` prepara a imagem, `-d` libera o terminal e `--wait` aguarda a partida. Confira `10.0.405`. A última linha abre o terminal dentro da bancada.

```bash
# dev
pwd
dotnet new classlib --dry-run -o "meu recibo"
exit
```

O diretório deve ser `/work`. O ensaio mostra o que o SDK criaria sem gravar nada. Lembre do espaço em “meu recibo”. Vamos usá-lo para testar o atalho.

## Um caminho completo

Crie a API e o projeto de testes. A solução reúne os dois e ajuda a fábrica de testes a localizar a aplicação.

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

**Arquivo `Reembolsos.slnx`**

```xml
<Solution>
  <Project Path="src/Api/Api.csproj" />
  <Project Path="tests/Checks/Checks.csproj" />
</Solution>
```

**Arquivo `src/Api/Program.cs`**

```csharp
using System.Collections.Concurrent;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

var pagos = new ConcurrentDictionary<int, int>();
app.MapPost("/despesas/{codigo:int}/reembolsos", (int codigo) =>
{
    if (codigo != 41) return Results.NotFound();
    const int centavos = 4280;
    if (!pagos.TryAdd(codigo, centavos)) return Results.Conflict();
    return Results.Ok(new { codigo, centavos });
});

app.Run();

public partial class Program;
```

Há uma única despesa no piloto. O número vem da rota, o valor vem do cadastro simulado no servidor. Imagine uma ficha com o número 41 e espaço para um único valor. Separamos duas ações no papel, procurar uma ficha vazia e preenchê-la. O que pode acontecer se dois atendentes terminarem a procura antes que o primeiro escreva?

`TryAdd` reúne a verificação e a inclusão numa operação **atômica**. Quem conseguir incluir a chave 41 recebe `true`. Quem encontrar a chave ocupada recebe `false`. Os pedidos ao mesmo servidor consultam o mesmo dicionário. Preveja agora a resposta se o servidor for fechado e aberto outra vez.

**Conferência.** Um novo processo começa com um dicionário vazio. A primeira tentativa depois da partida voltará a ser aceita. Vamos guardar essa dívida para o momento em que dois programas precisarem concordar.

**Arquivo `tests/Checks/Cenario.cs`**

```csharp
using Microsoft.AspNetCore.Mvc.Testing;

public sealed class Cenario : WebApplicationFactory<Program>
{
    public HttpClient Cliente() => CreateClient();
}
```

**Arquivo `tests/Checks/BalcaoTests.cs`**

```csharp
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

public class BalcaoTests
{
    [Fact]
    public async Task UsaValorDaDespesa()
    {
        using var servidor = new Cenario();
        using var http = servidor.Cliente();
        var ct = TestContext.Current.CancellationToken;
        using var r = await http.PostAsync("/despesas/41/reembolsos", null, ct);
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var dados = await r.Content.ReadFromJsonAsync<JsonElement>(ct);
        Assert.Equal(41, dados.GetProperty("codigo").GetInt32());
        Assert.Equal(4280, dados.GetProperty("centavos").GetInt32());
    }

    [Fact]
    public async Task SegundoCliqueEncontraConflito()
    {
        using var servidor = new Cenario();
        using var http = servidor.Cliente();
        var ct = TestContext.Current.CancellationToken;
        const string rota = "/despesas/41/reembolsos";
        using var primeiro = await http.PostAsync(rota, null, ct);
        using var segundo = await http.PostAsync(rota, null, ct);
        Assert.Equal(HttpStatusCode.OK, primeiro.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, segundo.StatusCode);
    }

    [Theory]
    [InlineData("999")]
    [InlineData("taxi")]
    public async Task CaminhoSemDespesa(string chave)
    {
        using var servidor = new Cenario();
        using var http = servidor.Cliente();
        var ct = TestContext.Current.CancellationToken;
        using var r = await http.PostAsync($"/despesas/{chave}/reembolsos", null, ct);
        Assert.Equal(HttpStatusCode.NotFound, r.StatusCode);
    }
}
```

A [fábrica de testes do ASP.NET Core](https://learn.microsoft.com/en-us/aspnet/core/test/integration-tests?view=aspnetcore-10.0) inicia a aplicação em memória. Cada teste ganha o próprio servidor. Os dois cliques precisam compartilhar o mesmo. Compare “taxi”, que o roteamento rejeita por não ser inteiro, e 999, que chega ao código de negócio.

```bash
# Máquina
docker compose exec dev dotnet build tests/Checks -warnaserror
docker compose exec dev dotnet test --project tests/Checks --no-build --minimum-expected-tests 4
docker compose exec dev dotnet test --project tests/Checks --filter-class BalcaoTests --minimum-expected-tests 1
docker compose down
```

A compilação trata avisos como erros. `--no-build` reutiliza o resultado recém-compilado. Ao editar, compile de novo ou retire essa opção. Confira quatro testes nas duas execuções. O filtro escolhe uma classe e o mínimo impede que uma seleção vazia pareça sucesso. A parada preserva o volume. Se o SDK avisar sobre verificação de workloads, confira a restauração e o resultado do build. A aula usa o SDK base sem cargas opcionais.

## Diminua a digitação

Crie `m` na raiz. A função `dev` desativa o terminal interativo com `-T` quando a entrada ou a saída está redirecionada. `fixed` rejeita argumentos que seriam ignorados. `"$@"` preserva cada argumento, inclusive espaços. O ramo `dotnet` permite experimentar comandos da documentação sem acrescentar novos atalhos.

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
  build [opções]      Compilar regra e testes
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
./m dotnet new classlib --dry-run -o "meu recibo"
./m build -warnaserror
./m only BalcaoTests
./m test
```

`./m test` equivale a `./m dotnet test --project tests/Checks`. Em `./m shell` use `dotnet test --project tests/Checks` e saia com `exit`. Para pausar e voltar, use `./m down` e `./m up`. Se surgir uma falha de permissão em `obj`, compare `id` na máquina e no container e corrija o `.env` antes de recriar o serviço.

## Exercício · O botão insistente

Execute `./m only Ausente` e depois `echo $?`. Troque temporariamente o retorno de conflito por `Results.Ok()`. Rode `./m only BalcaoTests`.

**Resposta comentada.** O filtro vazio devolve 8. A alteração na rota conserva um único lançamento, mas mente a Paulo sobre o segundo clique. O teste exige 409 e recebe 200. Restaure o conflito. O próximo requisito é abrir a mesma operação a outro programa.

**A seguir** · [2. Onde mora a decisão](02%20-%20Onde%20mora%20a%20decis%C3%A3o.md)
