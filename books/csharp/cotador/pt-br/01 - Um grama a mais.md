# 1. Um grama a mais

A balança da livraria marcou 1.000 gramas. Joana imprimiu o orçamento e colocou um cartão de agradecimento dentro da caixa. Na segunda pesagem apareceram 1.001 gramas. O frete subiu dois reais e cinquenta. Foi o cartão mais caro que a loja já mandou.

Antes de abrir o editor, decida se a transportadora errou. O contrato cobra R$ 9,00 por remessa e R$ 2,50 por quilo iniciado. O pacote pode pesar de um grama a trinta quilos. Na primeira pesagem há um quilo iniciado. Na segunda já há dois. O atendimento pode explicar R$ 11,50 e R$ 14,00 sem recorrer ao sistema.

Esse é o primeiro trabalho do **Cotador**. Se você pensou em criar uma interface de transportadora, guarde o esboço. Ainda não sabemos o que duas transportadoras teriam em comum. No livro [Design Patterns](https://www.informit.com/store/design-patterns-elements-of-reusable-object-oriented-9780201633610), Gamma, Helm, Johnson e Vlissides descrevem problemas de desenho que voltam a aparecer. Vamos procurar o problema concreto antes de assumir o custo de cada solução.

## A bancada de Joana

Comece com uma pasta vazia aberta no editor e no Bash. Salve os arquivos com finais de linha LF. Crie os subdiretórios ao salvar. Use Docker com Compose para containers Linux e acesso à internet na primeira execução. Não é preciso instalar o SDK, o banco ou as ferramentas HTTP no computador.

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

O SDK fica preso à mesma versão da imagem. A chave `test` seleciona a Microsoft.Testing.Platform. Mais adiante passaremos `--project` ao executor. O serviço inclui Bash, curl e jq para os ensaios da API e Python para a conferência editorial dos capítulos. O verificador acompanha o projeto de referência. Na sua montagem a conferência será feita pelos comandos e resultados indicados em cada capítulo. A pasta `/state` permite que um usuário comum crie o próprio perfil.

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
name: cotador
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
      - "127.0.0.1:${COTADOR_PORT:-5550}:5550"
volumes:
  perfil:
```

O editor trabalha na máquina. O serviço `dev` vê os mesmos arquivos em `/work`. O volume `perfil` guarda o cache entre partidas. Reservamos a porta 5550 no endereço local para o capítulo 12. Se já estiver ocupada, use `export COTADOR_PORT=5551` antes de iniciar. Em duas cópias simultâneas, escolha também nomes distintos com `export COMPOSE_PROJECT_NAME=cotador-joana`. Mantenha essas escolhas em todos os terminais da mesma cópia. Crie o `.env` abaixo na primeira montagem, em uma pasta sem arquivo desse nome. Para retomar, preserve o arquivo e comece pelo comando `docker compose up`.

```bash
# Máquina
(set -C; printf 'DEV_UID=%s\nDEV_GID=%s\n' "$(id -u)" "$(id -g)" > .env)
docker compose up -d --build --wait
docker compose exec dev dotnet --version
docker compose exec dev bash
```

Use a primeira linha só na criação do `.env`. Ela registra os IDs do usuário e do grupo para manter editáveis os arquivos gerados no Linux. `--build` prepara a imagem, `-d` devolve o terminal e `--wait` aguarda a partida. Confira `10.0.405`. O último comando deixa o prompt dentro do serviço.

```bash
# dev
pwd
dotnet new classlib --dry-run -o "meu frete"
exit
```

Espere `/work`. O ensaio mostra o que o SDK criaria sem escrever uma biblioteca extra. Vamos montar uma biblioteca e um executável de testes. A referência liga o teste ao produto. A solução lista ambos.

**Arquivo `src/Freight/Freight.csproj`**

```xml
<Project Sdk="Microsoft.NET.Sdk">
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
    <ProjectReference Include="../../src/Freight/Freight.csproj" />
    <PackageReference Include="xunit.v3" Version="4.0.4" />
  </ItemGroup>
</Project>
```

**Arquivo `Cotador.slnx`**

```xml
<Solution>
  <Project Path="src/Freight/Freight.csproj" />
  <Project Path="tests/Checks/Checks.csproj" />
</Solution>
```

## O que significa começar um quilo

Escreva na margem os intervalos de gramas que levam a um e dois quilos cobrados. De 1 a 1.000, queremos 1. De 1.001 a 2.000, queremos 2. Subtraia um antes de dividir por mil. Agora o primeiro intervalo inteiro cabe no quociente zero. Some um ao resultado. A conta usa gramas e centavos inteiros.

**Arquivo `src/Freight/Tariff.cs`**

```csharp
namespace Freight;

public static class Tariff
{
    public static int Price(int grams)
    {
        if (grams is < 1 or > 30_000)
            throw new ArgumentOutOfRangeException(nameof(grams));

        var kilos = 1 + (grams - 1) / 1000;
        return 900 + 250 * kilos;
    }
}
```

**Arquivo `tests/Checks/TariffTests.cs`**

```csharp
using Freight;
using Xunit;

public class TariffTests
{
    [Theory]
    [InlineData(1, 1150)]
    [InlineData(1000, 1150)]
    [InlineData(1001, 1400)]
    [InlineData(30000, 8400)]
    public void CobraQuiloIniciado(int grams, int expected) =>
        Assert.Equal(expected, Tariff.Price(grams));

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(30001)]
    public void RecusaPesoInvalido(int grams) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => Tariff.Price(grams));
}
```

```bash
# Máquina
docker compose exec dev dotnet build tests/Checks -warnaserror
docker compose exec dev dotnet test --project tests/Checks --no-build --minimum-expected-tests 7
docker compose exec dev dotnet test --project tests/Checks --filter-class TariffTests --minimum-expected-tests 1
docker compose down
```

O primeiro comando trata avisos como erros. O segundo usa a compilação anterior. Se editar um arquivo, compile de novo ou retire `--no-build`. O terceiro escolhe uma classe e exige que haja testes nela. As duas execuções devem passar com sete exemplos. O último comando para o serviço e preserva o perfil.

## Um atalho que deixa a CLI livre

Agora crie `m`. A função `dev` usa `-T` quando a entrada ou saída é redirecionada. A expansão `"$@"` preserva os argumentos, inclusive um nome de pasta com espaço. `fixed` rejeita opções que seriam ignoradas. O último comando de cada ramo devolve o resultado do programa chamado.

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
./m dotnet new classlib --dry-run -o "meu frete"
./m build -warnaserror
./m only TariffTests
./m test
```

Na máquina, `./m dotnet test --project tests/Checks` equivale a `./m test`. Em `./m shell` você pode digitar `dotnet test --project tests/Checks` e continuar explorando a CLI. Saia com `exit`. Para interromper o estudo, use `./m down`. Para voltar, use `./m up`. Se o SDK não conseguir criar `obj`, compare `id` na máquina e no serviço com o `.env` e recrie o serviço após a correção.

## Exercício · Um resultado sem testemunhas

Rode `./m only Ausente` e confira `echo $?`. Depois troque temporariamente a expressão dos quilos por `1 + grams / 1000` e rode a classe certa.

**Resposta comentada.** O filtro vazio termina com código 8 nesta bancada. A fórmula alterada cobra dois quilos por exatamente 1.000 g e 31 por 30.000 g. O cartão de Joana já não faz diferença. Restaure o cálculo e confirme os sete exemplos. Uma função curta foi suficiente para a primeira encomenda.

**A seguir** · [Duas etiquetas para a mesma caixa](02%20-%20Duas%20etiquetas%20para%20a%20mesma%20caixa.md)
