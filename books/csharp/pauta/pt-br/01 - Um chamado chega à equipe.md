# 1. Um chamado chega à equipe

Às 9h, Ana e Bruno abrem a mesma tela de suporte. O chamado 42 tem prioridade normal. O título diz “Erro ao imprmir”. Falta um **i**.

Ana descobre que a falha parou a impressão de etiquetas da expedição. Muda a prioridade para urgente e salva. Bruno, que abriu a tela antes da mudança, corrige o título e salva em seguida. Ao recarregar, ele vê o título corrigido e a prioridade normal.

**Faça uma aposta.** Para que isso aconteça, as duas requisições precisam chegar juntas ao servidor? No fim deste capítulo você terá os pedidos enviados, os códigos de resposta e o estado final. Use os três para defender sua resposta.

## Prepare dois terminais

Crie uma pasta nova para o Pauta. Você pode manter o Circula em outra pasta. Cada um tem seu próprio nome de projeto, porta e volume. Use um terminal de Linux, macOS ou WSL com acesso ao Docker para containers Linux. A primeira construção usa a internet para buscar a imagem e os pacotes.

```bash
# Máquina
docker version
docker compose version
mkdir pauta
cd pauta
mkdir -p dev src/Pauta.Api
```

Confirme que `docker version` mostra cliente e servidor e que você tem Compose v2 ou posterior. Mantenha dois terminais abertos na pasta `pauta`. Vamos chamar de **máquina** o ponto de partida. Mais adiante, **dev A** será o servidor e **dev B** fará o papel de cliente. São dois terminais no mesmo container. A e B identificam janelas, não as pessoas que editam.

Quando aparecer **Arquivo**, crie ou substitua todo o arquivo indicado. Os caminhos partem da pasta `pauta`. Use finais de linha LF. Comece pela imagem de desenvolvimento.

**Arquivo `dev/Dockerfile`**

```dockerfile
FROM mcr.microsoft.com/dotnet/sdk:10.0.405
RUN apt-get update \
    && apt-get install -y --no-install-recommends curl jq openssl python3 \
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

A imagem inclui a CLI do .NET, o compilador e o runtime do ASP.NET Core. `curl` faz requisições e `jq` permite conferir o JSON. OpenSSL fica disponível para experiências com certificados e Python para a conferência editorial. O SDK envia os arquivos gerados para a pasta de trabalho e guarda dados do usuário em `/state/student`. Criar essa pasta na entrada do container permite montar um volume vazio na primeira execução.

O comando `sleep infinity` mantém o ambiente disponível mesmo quando você para a API. O editor altera os arquivos na máquina. A montagem em `/work` faz esses arquivos aparecerem no container.

**Arquivo `compose.yaml`**

```yaml
name: pauta
services:
  dev:
    build: ./dev
    init: true
    user: "${DEV_UID:-1000}:${DEV_GID:-1000}"
    environment:
      ASPNETCORE_ENVIRONMENT: Development
    volumes:
      - .:/work
      - dev-home:/state
    ports:
      - "127.0.0.1:${PAUTA_HTTP_PORT:-5094}:5094"
volumes:
  dev-home:
```

O que está à esquerda de `:/work` é a sua pasta. Já `dev-home` é um volume administrado pelo Docker. O primeiro caminho guarda seu trabalho. O segundo permite reutilizar dados do SDK. Nenhum deles guarda o chamado 42, que vai existir na memória do processo da API.

O endereço `127.0.0.1` à esquerda da porta restringe a publicação à máquina local. Se a porta estiver ocupada, crie um arquivo `.env` ao lado do Compose e escreva `PAUTA_HTTP_PORT=5095`. Nesse caso, o navegador usa 5095 e o terminal B continua usando 5094.

Em Linux, consulte `id -u` e `id -g` na máquina. Se os resultados forem diferentes de 1000, escreva `DEV_UID=` e `DEV_GID=` no mesmo `.env`, cada um seguido do número correspondente em sua própria linha. Isso permite que o processo grave arquivos que você pode editar. Para usar duas cópias do Pauta ao mesmo tempo, dê à segunda um `COMPOSE_PROJECT_NAME` próprio no `.env` e escolha outra porta externa.

**Arquivo `global.json`**

```json
{
  "sdk": {
    "version": "10.0.405",
    "rollForward": "disable"
  }
}
```

Vamos usar [a linha LTS do .NET 10](https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet-core). O `global.json` pede exatamente o SDK da imagem. Com `rollForward` desativado, uma mudança de SDK exige rever os dois arquivos. Assim outra pessoa consegue repetir o laboratório com a mesma versão.

Se usar Git, estes dois arquivos mantêm configurações locais e resultados de build fora do histórico e preservam finais de linha nos scripts.

**Arquivo `.gitignore`**

```text
bin/
obj/
.env
.env.*
*.key
*.pfx
*.log
__pycache__/
/etapas/
```

**Arquivo `.gitattributes`**

```text
m text eol=lf
scripts/*.sh text eol=lf
```

### Ligue a bancada

```bash
# Máquina
docker compose up -d --build --wait
docker compose exec dev bash
```

`--build` prepara a imagem. `-d` deixa o container em segundo plano e `--wait` aguarda o início do serviço. Aqui o serviço é a bancada. Ainda não há uma API atendendo. `exec` inicia outro processo no serviço já ligado. O Bash que acabou de abrir é **dev A**.

```bash
# dev A
pwd
test -w /work && echo "Pasta gravável"
dotnet --version
dotnet --list-runtimes
```

Procure `/work`, `Pasta gravável`, SDK `10.0.405` e `Microsoft.AspNetCore.App 10.0.16`. Se o diretório não estiver gravável, reveja as permissões e o `.env`, saia com `exit` e repita a partida na máquina. No segundo terminal, rode `docker compose exec dev bash` para abrir **dev B**.

## Um recurso que cabe em duas linhas de JSON

Um recurso pode ser identificado por um endereço. Aqui só existe o chamado `/chamados/42`. Seu título e sua prioridade formam a representação que vamos enviar e receber em JSON. Por que começar com um endereço fixo? Para descobrir como uma edição se perde, basta acompanhar um único chamado e cada cópia dele.

**Arquivo `src/Pauta.Api/Pauta.Api.csproj`**

```xml
<Project Sdk="Microsoft.NET.Sdk.Web">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <StaticWebAssetsEnabled>false</StaticWebAssetsEnabled>
  </PropertyGroup>
</Project>
```

`Microsoft.NET.Sdk.Web` inclui a referência ao framework do ASP.NET Core. `net10.0` seleciona o conjunto de APIs disponíveis. `Nullable` habilita a análise de referências nulas no compilador. Uma requisição externa ainda precisa de validação. `ImplicitUsings` importa namespaces comuns do projeto Web. Com `StaticWebAssetsEnabled` em `false`, dispensamos a preparação de arquivos estáticos nesta API que só serve JSON. Na imagem deste laboratório, isso também evita que o monitor procure um manifesto de recursos estáticos ao recarregar o código. Se passar a servir uma interface Web, reveja essa decisão. [Arquivos estáticos no ASP.NET Core](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/static-files?view=aspnetcore-10.0)

**Arquivo `src/Pauta.Api/Program.cs`**

```csharp
var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

var ticket = new Ticket("Erro ao imprmir", "normal");

app.MapGet("/chamados/42", () => TypedResults.Ok(ticket));

app.MapPut("/chamados/42", (Ticket edit) =>
{
    ticket = edit;
    return TypedResults.NoContent();
});

app.Run();

record Ticket(string Title, string Priority);
```

`CreateBuilder` prepara o host com configuração e registro de serviços. `Build` monta a aplicação. Com [Minimal APIs](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/minimal-apis?view=aspnetcore-10.0), `MapGet` e `MapPut` associam um método e um caminho a uma função. `Run` inicia o servidor e mantém o processo em execução.

A função do GET consulta a variável `ticket`. A do PUT recebe um objeto criado a partir do JSON e substitui a referência inteira. Ambas capturam a mesma variável. Repare que a segunda função ignora o valor anterior. Estamos montando uma experiência local, com dados fictícios, sem autenticação e com entradas bem formadas. Essa primeira versão permite perder uma edição até quando cada pedido termina antes do próximo começar.

```bash
# dev A
dotnet build src/Pauta.Api
dotnet run --project src/Pauta.Api --no-launch-profile -- --urls http://0.0.0.0:5094
```

O primeiro comando verifica se o projeto compila. O segundo escolhe o projeto, ignora perfis locais de execução e passa à aplicação as opções depois de `--`. Com `0.0.0.0` o Kestrel escuta nas interfaces de rede do container, inclusive a usada pelo Docker para encaminhar a porta. Aguarde `Now listening on`. Deixe A aberto.

## Duas leituras e duas escritas

```bash
# dev B
url=http://127.0.0.1:5094/chamados/42
curl -i "$url"
curl -i "$url"
```

`-i` mostra os cabeçalhos junto com o corpo. Leia a linha com `200 OK` e procure `Content-Type`. O corpo traz os nomes das propriedades em *camel case*. O segundo GET mostra a mesma coisa. Agora cada pessoa tem sua cópia. Mantenha B aberto para preservar as variáveis.

```bash
# dev B
ana='{"title":"Erro ao imprmir","priority":"urgente"}'
bruno='{"title":"Erro ao imprimir","priority":"normal"}'
curl -i -X PUT "$url" --json "$ana"
curl -sS "$url" | jq .
```

`-X PUT` escolhe o método de substituição. `--json` envia o corpo com o tipo de conteúdo JSON. `204 No Content` comunica que a operação foi concluída e a resposta termina sem corpo. A leitura seguinte usa `-sS` para ocultar o medidor e manter mensagens de erro. O `jq` formata o corpo. Confirme `urgente` antes de avançar.

**Pare aqui por um momento.** Quem escreveu `normal` no pedido que Bruno está prestes a enviar? Foi uma escolha consciente dele ou um valor que a tela antiga ainda conservava?

```bash
# dev B
curl -i -X PUT "$url" --json "$bruno"
curl -sS "$url" | jq .
```

| Depois de | Resposta da escrita | Título lido | Prioridade lida |
| --- | --- | --- | --- |
| Abrir as telas | Sem escrita | Erro ao imprmir | normal |
| Ana salvar | 204 | Erro ao imprmir | urgente |
| Bruno salvar | 204 | Erro ao imprimir | normal |

A primeira edição chegou ao servidor e foi lida de volta. O segundo pedido continha o título novo **e** a prioridade antiga. O servidor substituiu os dois campos. Esse é o problema da atualização perdida. Os pedidos ficaram separados pelo tempo que você levou para ler este parágrafo. A sobreposição ocorreu no trabalho das duas pessoas.

## Faça o caminho curto depois de entender o completo

Pare a API com Ctrl+C em A. Use `exit` para voltar à máquina nessa janela. O segundo terminal pode ficar aberto. Para executar a CLI de fora, separe o prefixo `docker compose exec dev` do comando que você já conhece.

```bash
# Máquina
docker compose exec dev dotnet --version
docker compose exec dev dotnet build src/Pauta.Api
docker compose exec dev dotnet run --project src/Pauta.Api --no-launch-profile -- --urls http://0.0.0.0:5094
```

Pare de novo com Ctrl+C. Quando terminar o estudo, `docker compose down` encerrará as duas sessões e preservará o volume. Deixe a bancada ligada para testar o atalho. Quem trabalhar no projeto encontrará os comandos a seguir em um só arquivo, sem configurar o perfil do terminal.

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

sem_argumentos() {
    if [ "$#" -ne 0 ]; then
        echo "Argumento inesperado. Consulte ./m help" >&2
        exit 2
    fi
}

acao=${1:-help}
if [ "$#" -gt 0 ]; then shift; fi
case "$acao" in
    up)     sem_argumentos "$@"; docker compose up -d --build --wait ;;
    down)   sem_argumentos "$@"; docker compose down ;;
    shell)  sem_argumentos "$@"; dev bash ;;
    dotnet) dev dotnet "$@" ;;
    build)  dev dotnet build src/Pauta.Api "$@" ;;
    run)    sem_argumentos "$@"
            dev dotnet run --project src/Pauta.Api --no-launch-profile -- --urls http://0.0.0.0:5094 ;;
    help|-h|--help)
        cat <<'HELP'
Uso: ./m comando [argumentos]
  up | down | shell     Iniciar, encerrar ou abrir o Bash
  dotnet [argumentos]   Executar qualquer comando do SDK
  build [opções]        Compilar a API
  run                   Iniciar a API na porta interna 5094
HELP
        ;;
    *) echo "Comando desconhecido: $acao. Consulte ./m help" >&2; exit 2 ;;
esac
```

Salve o arquivo ao lado de `compose.yaml`. Na máquina, conceda permissão de execução uma vez. Se a pasta impedir execução direta, substitua `./m` por `sh m`.

```bash
# Máquina
chmod +x m
./m help
./m dotnet --version
./m build
./m run
```

### Por onde os argumentos passam?

Siga `./m dotnet build src/Pauta.Api`. O sistema chama `/bin/sh`. `set -eu` faz o script parar diante de uma falha simples ou uma variável indefinida. `cd` usa a pasta do script para encontrar o Compose. `acao` recebe `dotnet`. Se faltasse um argumento, escolheria a ajuda. `shift` tira a primeira palavra e o `case` escolhe o ramo que a atende.

A função `dev` recebe os argumentos restantes. `"$@"` preserva cada um separadamente, mesmo que um caminho tenha espaços. Quando a entrada ou a saída foi redirecionada, `-T` desativa o terminal virtual. A função `sem_argumentos` recusa opções extras nas operações de forma fixa. Cada `;;` termina um ramo e `esac` encerra a seleção. `cat` imprime as linhas de ajuda até encontrar `HELP` sozinho, no início de uma linha.

Imagine encontrar `dotnet new web --help` na documentação. É uma consulta aos parâmetros do modelo Web. Você não precisa criar outro atalho para experimentá-la.

| Terminal | Escolha uma das formas |
| --- | --- |
| Dentro de `dev` | `dotnet new web --help` |
| Máquina, comando completo | `docker compose exec dev dotnet new web --help` |
| Máquina, usando o script | `./m dotnet new web --help` |

Use `./m shell` quando quiser preservar variáveis em uma sessão. O SDK trabalha em `/work`. Use `./m dotnet` para experimentar livremente seus comandos. Reserve `./m up` e `./m down` para iniciar e encerrar a bancada. A cada etapa, vamos acrescentar ao script apenas o que já experimentamos.

## Exercício · Troque a ordem

Reinicie apenas a API para voltar ao estado inicial. Antes de enviar os pedidos, escreva o título e a prioridade que espera encontrar se Bruno salvar primeiro. Repita os dois PUTs na ordem inversa e consulte o chamado.

**Resposta comentada.** O último corpo é o de Ana. A urgência fica, e o erro de digitação volta. Se o servidor tivesse apenas uma fila que atendesse uma pessoa por vez, o resultado seria o mesmo. O que a API precisaria receber para distinguir uma edição feita sobre o estado atual de outra feita sobre uma cópia antiga?

No [próximo capítulo](02%20-%20Da%20conex%C3%A3o%20ao%20endpoint.md), vamos seguir uma chamada dentro do servidor. A [semântica de PUT na RFC 9110](https://www.rfc-editor.org/rfc/rfc9110.html#section-9.3.4) ajuda a separar a substituição do recurso das regras que ainda teremos de impor.
