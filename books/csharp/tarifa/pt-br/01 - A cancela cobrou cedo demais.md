# 1. A cancela cobrou cedo demais

A placa do estacionamento mudou às oito da manhã. “Dez minutos de tolerância.” Às 8h10, a cancela cobrou seis reais de Lia. Ela tinha entrado às oito em ponto. Nando, que cuida do caixa, pediu que a equipe corrigisse o programa antes da troca de turno.

Pegue uma folha. Um colega entendeu que a cobrança começa ao completar dez minutos. Outra colega diz que só começa depois. **Qual é o menor conjunto de horários que faz os dois discordarem?**

Um exemplo basta. Às 8h09 ambos dispensam a cobrança. Às 8h11 ambos cobram. Às 8h10 as respostas divergem. Nando confirma que os dez minutos completos ainda são gratuitos. Esta conversa cabe em um teste. Vamos fazê-lo falhar diante da regra antiga, que cobra seis reais em toda saída.

## Uma lista antes do primeiro método

| Pergunta para o caixa | O que sabemos |
| --- | --- |
| Qual o preço de dez minutos exatos? | Zero |
| O que acontece no primeiro instante seguinte? | O estacionamento volta a cobrar |
| Quando termina a primeira faixa paga? | Precisamos perguntar |
| A tolerância recomeça à meia-noite? | Precisamos perguntar |

Mantenha a lista aberta. Escolher uma linha orienta a próxima decisão. TDD vem de *test-driven development*, desenvolvimento guiado por testes. A pergunta que acabamos de escolher vem antes da alteração do programa. Em [Test Driven Development, de Kent Beck](https://www.informit.com/store/test-driven-development-by-example-9780137585274), o ciclo combina um exemplo que falha, uma implementação suficiente e a oportunidade de melhorar o desenho com a proteção dos testes. Aqui guardaremos os estados intermediários para conferir se a falha veio mesmo da hipótese escolhida.

## Monte a bancada a partir de uma pasta vazia

Abra o editor e o Bash na mesma pasta. Crie os subdiretórios ao salvar os arquivos. Use Docker com Compose para containers Linux. A primeira partida baixa imagens e pacotes. Os comandos de desenvolvimento vão rodar no serviço `dev`. Se mantiver duas cópias ao mesmo tempo, reserve um nome de projeto e uma porta para cada pasta. Dentro da mesma pasta, todos os terminais devem usar o mesmo nome e a mesma porta.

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

A versão do SDK coincide com a da imagem. Ao salvar os blocos, preserve a indentação e as linhas em branco. Use UTF-8 e finais de linha LF. A configuração de testes seleciona a [integração da Microsoft.Testing.Platform com o SDK](https://learn.microsoft.com/en-us/dotnet/core/testing/microsoft-testing-platform-integration-dotnet-test). Por isso indicaremos um projeto com `--project`. A imagem inclui os clientes da futura API e o interpretador usado na reconstrução editorial.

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
name: tarifa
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
      - "127.0.0.1:${TARIFA_PORT:-5540}:5540"
volumes:
  perfil:
```

A pasta do editor aparece como `/work`. O volume `perfil` conserva o cache entre partidas. A porta que usaremos mais tarde fica no endereço de loopback da máquina. A porta interna continua 5540. Crie o arquivo de identificação apenas na primeira montagem, em uma pasta sem `.env`.

```bash
# Máquina
(set -C; printf 'DEV_UID=%s\nDEV_GID=%s\n' "$(id -u)" "$(id -g)" > .env)
```

Se a porta externa estiver ocupada, acrescente `TARIFA_PORT=5541` ao `.env` antes de subir, se 5541 estiver livre. O Compose fixa o nome `tarifa` no arquivo. Para trabalhar em outra cópia ao mesmo tempo, dê a ela uma porta livre e um nome próprio, por exemplo `COMPOSE_PROJECT_NAME=tarifa-b`, uma variável por linha no `.env` dela. Assim todos os terminais da cópia apontam para a mesma bancada. Evite exportar valores diferentes no shell. Guarde cópias de segurança de arquivos C# fora da pasta compilada para não criar definições duplicadas.

```bash
# Máquina
docker compose up -d --build --wait
docker compose exec dev dotnet --version
docker compose exec dev bash
```

Os IDs ajudam a manter os arquivos editáveis pelo seu usuário. `--build` prepara a imagem, `-d` libera o terminal e `--wait` espera o serviço iniciar. Espere `10.0.405`. Agora o prompt pertence ao container.

```bash
# dev
pwd
dotnet new console --dry-run -o "pasta de teste"
exit
```

Confira `/work`. O ensaio do SDK mostra o que criaria sem gravar outro projeto. Vamos escrever uma biblioteca pequena e um executável de testes que a referencia. A solução mantém os dois juntos. Coloque os nomes e diretórios como aparecem nos caminhos abaixo. No Linux, a capitalização importa.

**Arquivo `src/Tarifa/Tarifa.csproj`**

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
    <ProjectReference Include="../../src/Tarifa/Tarifa.csproj" />
    <PackageReference Include="xunit.v3" Version="4.0.4" />
  </ItemGroup>
</Project>
```

**Arquivo `Tarifa.slnx`**

```xml
<Solution>
  <Project Path="src/Tarifa/Tarifa.csproj" />
  <Project Path="tests/Checks/Checks.csproj" />
</Solution>
```

## Vermelho · O preço de ontem

Recebemos esta versão simplificada do medidor. O caixa trabalha em centavos. `600` representa R$ 6,00. O tempo de permanência chega como uma duração.

**Arquivo `src/Tarifa/Meter.cs`**

```csharp
namespace Tarifa;

public static class Meter
{
    public static int Price(TimeSpan stay) => 600;
}
```

O [xUnit](https://xunit.net/docs/getting-started/v3/getting-started) usa `Fact` para marcar um exemplo sem parâmetros. Leia o teste do ponto de vista de Lia. Primeiro descrevemos a permanência. Depois pedimos o valor e o comparamos com a decisão de Nando.

**Arquivo `tests/Checks/MeterTests.cs`**

```csharp
using Tarifa;
using Xunit;

public class MeterTests
{
    [Fact]
    public void DezMinutosAindaSaoGratis()
    {
        var stay = TimeSpan.FromMinutes(10);
        var cents = Meter.Price(stay);
        Assert.Equal(0, cents);
    }
}
```

**Etapa `01r` · vermelho**

```bash
# Máquina
docker compose exec dev dotnet build tests/Checks -warnaserror
docker compose exec dev dotnet test --project tests/Checks --no-build
```

Confira `echo $?` logo depois do teste. Na bancada, uma comparação que falhou deu 2. Guarde também o nome e a diferença, pois o código sozinho não identifica a causa. O primeiro comando compila também a biblioteca e trata avisos como erros. O segundo reutiliza a compilação. Procure o nome `DezMinutosAindaSaoGratis`, o esperado 0 e o recebido 600. Um pacote ausente ou uma classe que não compila pede conserto na bancada. Só a comparação que acabou de falhar mostra que o teste é capaz de acusar o problema observado por Lia.

## Verde · A mudança mínima

Por enquanto temos uma única obrigação registrada. Experimente uma resposta constante. Anote o desconforto de ver o estacionamento gratuito para todos. Ele indica qual exemplo precisamos escrever a seguir.

**Em `src/Tarifa/Meter.cs`, substitua**

```csharp
public static class Meter
{
    public static int Price(TimeSpan stay) => 600;
}
```

**Por**

```csharp
public static class Meter
{
    public static int Price(TimeSpan stay) => 0;
}
```

**Etapa `01g` · verde**

```bash
# Máquina
docker compose exec dev dotnet test --project tests/Checks
docker compose exec dev dotnet test --project tests/Checks --filter-class MeterTests --minimum-expected-tests 1
docker compose down
```

Desta vez retiramos `--no-build` porque o código mudou. O filtro limita a classe e exige um caso descoberto. Espere um teste aprovado em cada execução. A parada preserva os arquivos e o volume de perfil. Se o segundo comando disser que a classe não existe, verifique a grafia de `MeterTests` e o diretório de onde abriu o terminal. Hoje não há duplicação a remover. Refatorar faz sentido quando conseguimos nomear a melhoria e preservar as observações.

## Só agora guarde os comandos

Crie `m` na raiz. A função `dev` distingue uma conversa com o terminal de uma chamada redirecionada. `"$@"` preserva os argumentos, inclusive espaços. `fixed` rejeita opções em operações fechadas. A entrada `dotnet` mantém livre a CLI para você aplicar um exemplo da documentação sem esperar por outro atalho.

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
./m dotnet new console --dry-run -o "pasta de teste"
./m build -warnaserror
./m only MeterTests
./m test
```

Com `./m shell` você entra em `dev` e usa `dotnet test --project tests/Checks`. Na máquina, o mesmo pedido pode ser feito com `./m dotnet test --project tests/Checks` ou `./m test`. Dentro do container, o SDK roda com o usuário configurado. Se a compilação não conseguir criar `obj`, confira `id` dentro e fora da bancada e os dois valores do `.env`. Depois de corrigi-los, recrie o serviço. Use `./m down` para parar e `./m up` ao retomar. Deixe a bancada ligada durante a leitura.

### Como experimentar sem perder a versão que passou

Quando um exercício pedir uma cópia, duplique a pasta de estudo ao lado da original, com os arquivos de configuração. Na cópia, confira o `.env` e ajuste `COMPOSE_PROJECT_NAME` e `TARIFA_PORT` para valores livres antes de abrir a bancada. Só mudar de pasta não troca o código montado em um serviço que já está rodando. Execute `./m up` na cópia, faça o exercício ali e encerre com `./m down` nessa mesma pasta. Volte à original para continuar. Se o exercício alterar só um arquivo, você também pode guardar o original fora da árvore, experimentar na bancada atual e restaurar o arquivo antes de repetir os testes.

## Exercício · Um verde fácil demais

Rode `./m only Ausente` e confira `echo $?` logo em seguida. Depois tente escrever em uma linha o que o teste que passou garante.

**Resposta comentada.** O filtro sem correspondência terminou com código 8 na bancada. O caso conhecido comprova o preço de dez minutos exatos. A próxima pergunta custa dinheiro. Qual permanência curta exige um resultado diferente de zero?

## A prova que falta no caixa

O programa agora devolve zero para a permanência de Lia. Como você convenceria Nando de que o caixa ainda sabe cobrar?

**Resposta comentada.** Repita a entrada das oito e avance a saída um instante além das oito e dez. Se o resultado continuar zero, o primeiro exemplo passou porque o programa devolve sempre o mesmo valor. Você encontrou a próxima pergunta. Deixe a correção para o ciclo seguinte.

**A seguir** · [O primeiro instante pago](02%20-%20O%20primeiro%20instante%20pago.md)
