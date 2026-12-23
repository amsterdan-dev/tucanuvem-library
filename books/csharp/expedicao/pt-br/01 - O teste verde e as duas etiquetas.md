# 1. O teste verde e as duas etiquetas

O primeiro chamado do turno diz que a etiqueta não chegou. Bia clicou de novo e imprimiu a que apareceu. À tarde vieram duas cobranças para a mesma caixa.

Caio repetiu o envio na máquina dele. Recebeu uma etiqueta com a remessa correta e o peso correto. Escreveu um teste para guardar essa evidência. **Se o teste passar, qual parte do relato de Bia continuará sem explicação?**

Vamos começar por esse teste incompleto. Guarde o defeito no código até o próximo capítulo. Precisamos vê-lo acontecer.

## Prepare uma mesa que outro colega possa montar

Abra um Bash em uma pasta vazia, sem outro arquivo `.env`. Crie as subpastas pelo editor. A primeira montagem precisa de rede para baixar imagens e pacotes. As próximas aproveitarão o cache.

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

O primeiro arquivo mantém resultados e configuração local fora do Git. O segundo conserva finais de linha Unix nos scripts. Mesmo sem Git, salve os arquivos em UTF-8 e escolha LF no editor.

**Arquivo `global.json`**

```json
{
  "sdk": { "version": "10.0.405", "rollForward": "disable" },
  "test": { "runner": "Microsoft.Testing.Platform" }
}
```

O SDK vem da imagem. O arquivo fixa a versão e faz `dotnet test` usar o [Microsoft.Testing.Platform](https://learn.microsoft.com/en-us/dotnet/core/tools/dotnet-test-mtp). Essa escolha explica a opção `--project` que usaremos adiante. Se encontrar um exemplo com outra sintaxe, confira primeiro qual executor o exemplo usa.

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

O serviço inclui `curl` para enviar requisições e `jq` para examinar JSON. O Python será usado nas provas de concorrência e no parceiro simulado. A equipe editorial também o usa para conferir as etapas. Você não precisa criar o verificador editorial. Nenhuma dessas ferramentas precisa ficar na máquina. Criamos a área de estado durante a construção. O processo que vai compilar e testar usa um usuário sem privilégios. A entrada cria um diretório pessoal privado nesse volume e entrega o controle ao comando recebido.

**Arquivo `compose.yaml`**

```yaml
name: expedicao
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
      - "127.0.0.1:${EXP_PORT:-5097}:5097"
volumes:
  perfil:
```

O ponto à esquerda de `/work` é a pasta que você está editando. O volume `perfil` guarda o cache do SDK. A API vai escutar na porta 5097 dentro do container. Publicamos apenas no loopback da máquina. Se a porta estiver ocupada, acrescente `EXP_PORT=5098` ao arquivo `.env` depois de criá-lo e antes de subir o serviço. Os comandos dentro de `dev` continuam usando 5097.

Ao usar duas cópias em paralelo, separe também o nome do projeto. O nome `expedicao` está fixado no arquivo. Mudar apenas de pasta ou de porta pode fazer as duas cópias usarem o mesmo serviço e o mesmo volume. Na segunda cópia, após criar o `.env` abaixo e antes do primeiro `docker compose up`, inclua nele as linhas `COMPOSE_PROJECT_NAME=exp-b` e `EXP_PORT=5102`, se o nome e a porta estiverem livres. Substitua as entradas se já existirem. Assim os terminais A e B na pasta dessa cópia usam o mesmo projeto. Confira se nenhum deles exporta essas variáveis com outros valores.

```bash
# Máquina, uma vez na pasta nova
(set -C; printf 'DEV_UID=%s\nDEV_GID=%s\n' "$(id -u)" "$(id -g)" > .env)
```

Os identificadores evitam que o SDK deixe arquivos de outro dono no Linux. Use uma conta comum. `set -C` impede substituir acidentalmente um arquivo existente. Se estiver usando um terminal Linux no Windows, prefira uma pasta no sistema de arquivos dessa distribuição.

```bash
# Máquina
docker compose up -d --build --wait
docker compose exec dev id
docker compose exec dev dotnet --version
docker compose exec dev bash
```

`--build` prepara a imagem, `-d` mantém o serviço em segundo plano e `--wait` aguarda a partida. O processo ocioso mantém a bancada disponível. Ainda não há uma aplicação atendendo. Confira o usuário e a versão `10.0.405`. O último comando abre um shell persistente.

```bash
# dev
pwd
dotnet --version
dotnet new console --dry-run -o 'pasta de teste'
exit
```

Você deve estar em `/work`. A simulação mostra o que o modelo criaria sem escrever o projeto. Vamos criar os arquivos abaixo pelo editor para que cada opção tenha um motivo visível.

## Dê à transportadora uma memória pequena

**Arquivo `src/Shipping/Shipping.csproj`**

```xml
<Project Sdk="Microsoft.NET.Sdk.Web">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>
</Project>
```

O SDK Web traz o necessário para uma API mínima. Uma remessa possui um identificador e um peso em gramas. A transportadora recebe também uma chave para reconhecer repetições. Se a resposta demorar demais, o balcão tenta uma segunda vez.

**Arquivo `src/Shipping/Dispatch.cs`**

```csharp
namespace Shipping;

public record Parcel(Guid Shipment, int Grams);
public record Label(Guid Shipment, int Grams, int Number);

public interface ICarrier
{
    Label Issue(Guid key, Parcel parcel);
}

public sealed class Desk(ICarrier carrier)
{
    public Label Send(Parcel parcel)
    {
        Label Attempt() => carrier.Issue(Guid.NewGuid(), parcel);
        try
        {
            return Attempt();
        }
        catch (TimeoutException)
        {
            return Attempt();
        }
    }
}
```

Marque onde a chave nasce. Leia `Attempt` como se o primeiro pedido tivesse sido atendido e a resposta tivesse sumido. O que a segunda tentativa vai enviar?

**Arquivo `src/Shipping/Depot.cs`**

```csharp
namespace Shipping;

public sealed class KeyConflict : Exception;

public sealed class Depot : ICarrier
{
    private readonly Dictionary<Guid, Label> labels = [];
    private readonly Lock gate = new();

    public int Count { get { lock (gate) return labels.Count; } }

    public Label Issue(Guid key, Parcel parcel)
    {
        lock (gate)
        {
            if (labels.TryGetValue(key, out var saved))
            {
                if (saved.Shipment != parcel.Shipment || saved.Grams != parcel.Grams)
                    throw new KeyConflict();
                return saved;
            }
            var label = new Label(parcel.Shipment, parcel.Grams, labels.Count + 1);
            labels.Add(key, label);
            return label;
        }
    }
}
```

Nosso depósito simula a transportadora. Para uma chave conhecida, devolve a etiqueta anterior ou recusa dados incompatíveis. Para uma chave nova, emite um número. A trava cobre a consulta e a inclusão. A memória vale apenas dentro desse processo. A contagem dará a Bia uma forma de auditar o resultado.

**Arquivo `src/Shipping/Program.cs`**

```csharp
using Shipping;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton<ICarrier, Depot>();
builder.Services.AddScoped<Desk>();
var app = builder.Build();

app.MapPost("/etiquetas", (Parcel parcel, Desk desk) =>
{
    if (parcel.Shipment == Guid.Empty || parcel.Grams <= 0)
        return Results.BadRequest();
    try
    {
        return Results.Ok(desk.Send(parcel));
    }
    catch (KeyConflict)
    {
        return Results.Conflict();
    }
});

app.Run();
```

O registro único de `Depot` faz duas requisições no mesmo servidor verem as mesmas etiquetas. Cada requisição recebe um `Desk` próprio. Este primeiro contrato recusa remessa vazia e peso não positivo. Os limites comerciais vão entrar no capítulo 3.

## Escreva o teste que Caio trouxe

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
    <ProjectReference Include="../../src/Shipping/Shipping.csproj" />
    <PackageReference Include="xunit.v3" Version="4.0.4" />
  </ItemGroup>
</Project>
```

A referência liga o projeto de testes ao da aplicação. O sentido importa. A aplicação não precisa conhecer o xUnit. A família [xUnit.net v3](https://xunit.net/docs/getting-started/v3/microsoft-testing-platform) fornece um executável de testes. A versão do pacote instalado nesta bancada é 4.0.4. O nome da família e o número da versão do pacote evoluem separadamente.

**Arquivo `tests/Checks/DispatchTests.cs`**

```csharp
using Shipping;
using Xunit;

public class DispatchTests
{
    [Fact]
    public void RespostaNormalIdentificaARemessa()
    {
        var parcel = new Parcel(Guid.Parse("11111111-1111-4111-8111-111111111111"), 500);
        var desk = new Desk(new Depot());

        var label = desk.Send(parcel);

        Assert.Equal(parcel.Shipment, label.Shipment);
        Assert.Equal(500, label.Grams);
    }
}
```

O atributo `Fact` marca um caso concreto. As linhas em branco separam preparação, ação e conferência. O nome diz qual fato pretendemos defender. Uma resposta com peso errado deve reprovar esse teste.

```bash
# Máquina
docker compose exec dev dotnet restore tests/Checks
docker compose exec dev dotnet build tests/Checks -warnaserror
docker compose exec dev dotnet test --project tests/Checks --minimum-expected-tests 1
```

O primeiro comando resolve as dependências, o segundo compila também a aplicação e eleva avisos de compilação a erros. O terceiro exige pelo menos um teste. Espere um caso aprovado. Agora vamos ouvir a cliente.

## Faça o mesmo pedido duas vezes

```bash
# Máquina A
docker compose exec dev dotnet run --project src/Shipping --no-launch-profile -- --urls http://0.0.0.0:5097
```

Espere a mensagem de escuta. `--no-launch-profile` evita depender da configuração de uma IDE. Depois de `--`, os argumentos chegam à aplicação. O endereço permite que o tráfego encaminhado pelo Docker alcance o servidor.

```bash
# Máquina B
docker compose exec dev bash
```

```bash
# dev B
api=http://127.0.0.1:5097/etiquetas
data='{"shipment":"11111111-1111-4111-8111-111111111111","grams":500}'
curl -fsS "$api" --json "$data" | jq .
curl -fsS "$api" --json "$data" | jq .
exit
```

Na bancada recém-iniciada, procure `number`. Primeiro 1, depois 2. Cada resposta, vista sozinha, satisfaz o teste de Caio. O problema só aparece quando alguém compara os efeitos. Aqui repetimos manualmente o pedido. Ainda falta provocar a perda da primeira resposta dentro do envio. Pare A.

## Observe uma mudança e guarde os comandos

```bash
# Máquina A
docker compose exec dev dotnet watch --project src/Shipping run --no-launch-profile -- --urls http://0.0.0.0:5097
```

O observador procura edições na pasta montada. Em `Dispatch.cs`, coloque temporariamente `Console.WriteLine("Envio iniciado");` logo antes do `try`. Em B, repita os dois blocos anteriores desde `docker compose exec dev bash`, desta vez enviando só o primeiro `curl`. Defina `api` e `data` novamente, pois o `exit` encerrou a sessão. Procure a mensagem em A e volte à máquina em B com `exit`. Se o SDK pedir reinício, aceite. Desfaça a linha, salve e pare A. Esse diagnóstico simples permite distinguir um erro antes da chamada ao balcão de um problema na transportadora. Não registre o corpo de pedidos reais.

Por fim, `docker compose down` encerra o serviço e mantém o volume. Pode experimentá-lo agora e usar o comando de partida já conhecido. Para a rotina, crie este arquivo na raiz.

**Arquivo `m`**

```sh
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
    watch) fixed "$@"; dev dotnet watch --project src/Shipping run --no-launch-profile -- --urls http://0.0.0.0:5097 ;;
    run) fixed "$@"; dev dotnet run --project src/Shipping --no-launch-profile -- --urls http://0.0.0.0:5097 ;;
    help|-h|--help)
        cat <<'HELP'
Uso: ./m comando [argumentos]
  up | down | shell   Iniciar, parar ou abrir a bancada
  dotnet [opções]     Acessar a CLI do SDK
  build [opções]      Compilar API e testes
  test [opções]       Executar a suíte em dev
  watch               Acompanhar alterações da API
  run                 Iniciar a API na porta interna 5097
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
./m build -warnaserror
./m test --minimum-expected-tests 1
./m dotnet new console --dry-run -o 'pasta de teste'
```

`./m shell` mantém o terminal aberto. `./m dotnet` encaminha cada argumento com `"$@"`, inclusive o nome que contém espaços. `dev` desliga o terminal virtual quando há redirecionamento. A função `fixed` recusa argumentos que seriam ignorados. Você ainda pode usar livremente o SDK. Para adaptar um comando de documentação, mantenha `dotnet …` dentro de `dev` ou acrescente `./m` na frente na máquina.

## Exercício · Um teste verde pode estar certo?

Troque temporariamente o peso esperado no teste por 501. Rode `./m test` e consulte `echo $?` imediatamente depois. Restaure 500 e repita.

**Resposta comentada.** A expectativa de 501 falha e o código de saída é diferente de zero. O teste original é sensível a uma alteração de peso. Ele nunca compara duas emissões. A primeira informação vale a pena conservar enquanto acrescentamos a segunda. Para uma discussão sobre o que torna um teste útil, veja as [práticas de testes de unidade da equipe .NET](https://learn.microsoft.com/en-us/dotnet/core/testing/unit-testing-best-practices).

**A seguir** · [Uma resposta perdida, uma etiqueta](02%20-%20Uma%20resposta%20perdida%2C%20uma%20etiqueta.md)
