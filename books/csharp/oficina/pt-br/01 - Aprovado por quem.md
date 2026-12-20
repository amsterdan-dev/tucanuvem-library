# 1. Aprovado por quem

— Pode desmontar, Bia. Já está aprovado.

Rui empurra a ordem de serviço pelo balcão. Bia lê o papel e devolve a chave do carro.

— Quem aprovou?

— O cliente. Acabei de falar com ele.

— E a garantia?

Rui olha para a tela. Há uma caixa marcada ao lado da palavra **Aprovado**. O sistema guardou a resposta e perdeu a pergunta.

Antes de abrir o editor, desenhe dois quadrados. Escreva em um o que Rui sabe e, no outro, o que Bia precisa confirmar com a garantia. O piloto da oficina cobre apenas reparos em que as duas decisões são obrigatórias. Nenhuma delas substitui a outra. Um serviço particular pago integralmente pelo cliente ficaria fora deste combinado.

| Cliente aceitou o orçamento | Garantia autorizou a cobertura | Bia pode iniciar |
| --- | --- | --- |
| Não | Não | Não |
| Sim | Não | Não |
| Não | Sim | Não |
| Sim | Sim | Sim |

Escolha duas linhas que a tela antiga confundia. Agora pergunte qual seria a próxima ligação de Rui em cada uma. A diferença entre os telefonemas já justifica mudar o modelo.

## O primeiro compromisso do modelo

Em Domain-Driven Design, ou DDD, o conhecimento de quem trabalha com o problema orienta o desenho do software. Um modelo é uma seleção de conceitos e relações útil para decidir alguma coisa. A tabela escolheu ignorar a cor do carro e conservar a origem das duas decisões. Se amanhã a venda de tinta depender da cor, outra conversa poderá mudar essa escolha.

[Eric Evans, ao revisitar o DDD](https://www.dddcommunity.org/library/evans_2009_1/), dá destaque à linguagem, às fronteiras dos modelos e à parte central do negócio. Vamos começar com um exemplo pequeno o suficiente para Rui e Bia conseguirem corrigir juntos.

## Monte a bancada

Abra uma pasta vazia em um editor e no Bash. Crie cada subpasta ao salvar o arquivo correspondente. Use UTF-8 e finais de linha LF. A máquina precisa de Docker com Compose para containers Linux e internet na primeira partida. Volte a prever acesso à rede no capítulo 9 para a biblioteca do SQLite, no 12 para os testes da API e no 13 para a imagem de entrega. O cache do SDK de desenvolvimento pode estar completo e ainda faltar uma camada da imagem final. SDK, bibliotecas de teste, banco e clientes HTTP rodam nos containers.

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

O primeiro arquivo mantém caches e configurações locais fora do versionamento. O segundo protege os finais de linha dos scripts. O terceiro fixa a versão do SDK que vem na imagem e escolhe a Microsoft.Testing.Platform para executar os exemplos.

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
name: oficina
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
      - "127.0.0.1:${OFICINA_PORT:-5560}:5560"
volumes:
  perfil:
```

O editor grava na máquina. O serviço `dev` enxerga a mesma pasta em `/work`. O volume `perfil` preserva o cache em `/state`. O diretório pessoal é criado pelo usuário do serviço. A imagem já traz curl e jq para a API e Python para a reconstrução editorial.

A porta 5560 fica no endereço local da máquina. Se estiver ocupada, rode `export OFICINA_PORT=5561` antes de subir. Para estudar com outra cópia simultânea, reserve também um nome, por exemplo `export COMPOSE_PROJECT_NAME=oficina-bia`. Repita a escolha em todos os terminais dessa cópia.

```bash
# Máquina
printf 'DEV_UID=%s\nDEV_GID=%s\n' "$(id -u)" "$(id -g)" > .env
docker compose up -d --build --wait
docker compose exec dev dotnet --version
docker compose exec dev bash
```

Use a primeira linha apenas para criar o `.env` novo. Os identificadores ajudam a manter editáveis os arquivos gerados no Linux. `--build` prepara a imagem, `-d` libera o terminal e `--wait` espera o serviço iniciar. Confira `10.0.405`. O último comando abre uma sessão dentro de `dev`.

```bash
# dev
pwd
dotnet new classlib --dry-run -o "minha oficina"
exit
```

Espere `/work`. O ensaio mostra o que o SDK criaria sem gravar outra biblioteca. Vamos digitar a estrutura mínima. O projeto de testes referencia Execução. A solução lista os projetos que o editor pode abrir em conjunto.

**Arquivo `src/Execucao/Execucao.csproj`**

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
    <ProjectReference Include="../../src/Execucao/Execucao.csproj" />
    <PackageReference Include="xunit.v3" Version="4.0.4" />
  </ItemGroup>
</Project>
```

**Arquivo `Oficina.slnx`**

```xml
<Solution>
  <Project Path="src/Execucao/Execucao.csproj" />
  <Project Path="tests/Checks/Checks.csproj" />
</Solution>
```

## Uma frase que Bia consegue ler

**Arquivo `src/Execucao/Politica.cs`**

```csharp
namespace Execucao;

public static class PoliticaDeLiberacao
{
    public static bool Permite(bool clienteAceitou, bool garantiaAutorizou) =>
        clienteAceitou && garantiaAutorizou;
}
```

**Arquivo `tests/Checks/LinguagemTests.cs`**

```csharp
using Execucao;
using Xunit;

public class LinguagemTests
{
    [Theory]
    [InlineData(false, false, false)]
    [InlineData(true, false, false)]
    [InlineData(false, true, false)]
    [InlineData(true, true, true)]
    public void ExigeAsDuasDecisoes(bool aceite, bool cobertura, bool podeIniciar)
    {
        var resultado = PoliticaDeLiberacao.Permite(
            clienteAceitou: aceite, garantiaAutorizou: cobertura);
        Assert.Equal(podeIniciar, resultado);
    }
}
```

A tabela ganhou uma linha de teste por combinação. Os argumentos nomeados ajudam a perceber se alguém trocou as colunas. Pronuncie `PoliticaDeLiberacao.Permite` como uma pergunta do balcão. Ela responde à parte conhecida da regra. Ainda não representamos **qual** orçamento foi aceito.

```bash
# Máquina
docker compose exec dev dotnet build tests/Checks -warnaserror
docker compose exec dev dotnet test --project tests/Checks --no-build --minimum-expected-tests 4
docker compose exec dev dotnet test --project tests/Checks --filter-class LinguagemTests --minimum-expected-tests 1
docker compose down
```

A compilação trata avisos como erros. `--no-build` reaproveita o que acabou de ser compilado. Após editar, retire essa opção ou compile novamente. O filtro escolhe uma classe e o mínimo impede que uma seleção vazia pareça sucesso. Confira quatro casos nas duas execuções. A parada conserva o volume de perfil.

Na primeira restauração da bancada, o SDK também exibiu `An issue was encountered verifying workloads`. Os projetos aqui usam o SDK base e pacotes NuGet. Confira a conclusão do build e a contagem de testes. Uma falha na restauração de um pacote impede continuar. Nesse caso, verifique o acesso à rede do Docker, repita o build e só avance quando os quatro exemplos passarem.

## Guarde o trabalho repetitivo

Crie `m` na raiz. A função `dev` usa `-T` quando a chamada não tem um terminal interativo. `fixed` rejeita argumentos que seriam ignorados. A expansão `"$@"` preserva espaços e opções. O ramo `dotnet` deixa o SDK inteiro à disposição. Você pode adaptar um exemplo de documentação sem precisar criar um atalho novo.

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
./m dotnet new classlib --dry-run -o "minha oficina"
./m build -warnaserror
./m only LinguagemTests
./m test
```

Na máquina, `./m dotnet test --project tests/Checks` equivale a `./m test`. Dentro de `./m shell` digite `dotnet test --project tests/Checks` e saia com `exit`. Para pausar, use `./m down`. Para retomar, `./m up`. Se o SDK não conseguir criar `obj`, compare `id` dentro e fora da bancada, confira os identificadores do `.env` e recrie o serviço depois da correção.

## Exercício · Um sinal trocado

Rode `./m only Ausente` e confira `echo $?`. Depois troque temporariamente `&&` por `||`, rode a classe correta e procure na saída os argumentos de cada falha.

**Resposta comentada.** O filtro vazio terminou com código 8 na bancada. O “ou” libera indevidamente as duas linhas em que só uma pessoa confirmou. Se tivéssemos testado apenas os extremos, os dois programas teriam passado. Restaure o “e” e confira os quatro exemplos.

**A seguir** · [2. O preço não mudou](02%20-%20O%20pre%C3%A7o%20n%C3%A3o%20mudou.md)
