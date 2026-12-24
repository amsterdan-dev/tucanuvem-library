# 1. Do Circula à primeira resposta da loja

## Mapa do capítulo

- Dizer o que a loja promete quando alguém coloca um produto no carrinho.
- Fazer um programa em C# responder pelo endereço da loja.
- Acompanhar uma edição desde o arquivo salvo até a resposta que chega ao terminal.

## O que a loja prometeu a Ana e Bruno?

Ana abre o carrinho e vê uma caneca. Na outra ponta da cidade, Bruno também vê uma caneca no dele. Os dois estão olhando para a última unidade da loja. Algum dos carrinhos está errado?

Depende do significado de “adicionar”. Em uma loja que guarda o produto já nesse momento, o primeiro carrinho poderia impedir o segundo de levar a caneca. Ana poderia fechar a página e ir dormir. Quando a loja deveria liberar o produto para Bruno?

No Balcão, cada carrinho é uma lista do que a pessoa **quer comprar**. A loja só separa o produto quando aceita o pedido. Por isso, os dois carrinhos podem mostrar a caneca. Quando Ana e Bruno pedirem a última unidade, a loja terá de aceitar um pedido e explicar ao outro comprador que o produto acabou.

Se você estudou o Circula, pense na etiqueta que identifica um exemplar da biblioteca. Duas cópias do mesmo livro podem ter etiquetas diferentes. Nossa loja pode entregar qualquer caneca daquele modelo. Basta saber quantas restam. Com duas, podemos atender a dois pedidos de uma unidade. Com uma, só podemos atender a um. Essa regra vai nos servir de teste no capítulo 14.

## Qual é a primeira pergunta que o programa pode responder?

Imagine que o botão de compra ficou girando. A loja chegou a receber o pedido? Antes de investigar o estoque, queremos saber se conseguimos falar com o programa. Vamos dar a ele um endereço só para isso, `/health/live`. Ao receber uma consulta nesse endereço, o programa deve responder `{"status":"ok"}`.

Essa conversa já tem duas partes. Um cliente faz uma pergunta e o programa devolve a resposta. O conjunto de operações que oferecemos a outros programas é a **API** da loja. Vamos usar HTTP, o protocolo que o navegador também usa para pedir uma página. Hoje o cliente será um comando no terminal.

Antes de escrever o código, complete a frase “Se eu receber `ok`, sei que …”. Guarde a resposta. Conseguir falar com a loja prova que ela consegue guardar um pedido? No capítulo 4 vamos desligar o banco e repetir a pergunta.

## Abra o laboratório

Use Bash e Docker Engine no Linux com o plugin Compose. No Docker Desktop, use containers Linux, versão 4.34 ou posterior e habilite [a rede do host](https://docs.docker.com/engine/network/drivers/host/) para as consultas do terminal. No Windows, trabalhe no Bash do WSL integrado ao Docker. O editor pode ser o que você preferir. A compilação acontece no container.

Confirme que o Docker está respondendo.

```bash
docker version
docker compose version
```

Comece em uma pasta vazia e crie a raiz do laboratório. Os caminhos de **Arquivo** ao longo do livro são relativos a essa raiz.

```bash
mkdir -p eshop-livro/src/Shop.Api
cd eshop-livro
```

## Escreva o menor host que consegue responder

**Arquivo `src/Shop.Api/Program.cs`**

```csharp
var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

app.MapGet("/health/live", () => TypedResults.Ok(new { status = "ok" }));
app.Run();
```

O compilador cria o ponto de entrada a partir dessas instruções de topo. `args` contém os argumentos com que o processo foi chamado. `CreateBuilder(args)` prepara a hospedagem, a configuração, os serviços do framework e os logs. `Build()` cria a aplicação com essa configuração. A partir daí registramos as rotas que farão parte do pipeline HTTP. [Minimal APIs no ASP.NET Core](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/minimal-apis?view=aspnetcore-10.0)

`MapGet` associa um método HTTP e um caminho à função que responderá. A expressão `() => ...` define uma função sem parâmetros. Ela é registrada quando o processo inicia e executada quando uma requisição corresponde à rota. `new { status = "ok" }` cria um objeto de tipo anônimo conhecido pelo compilador. `TypedResults.Ok` descreve o resultado HTTP, com código `200` e o objeto como corpo. O framework serializa o objeto em JSON ao executar esse resultado.

`Run()` inicia o host. O Kestrel abre a porta de escuta e o processo permanece disponível para receber requisições até que seja encerrado. Se retirarmos `Run()`, o processo poderá completar a configuração sem chegar a servir HTTP. Programas de terminal, como o Circula no início, podem terminar assim que escrevem o resultado. Servidores precisam continuar ativos para atender a próxima chamada. [Servidor Kestrel](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/servers/kestrel?view=aspnetcore-10.0)

Quando uma regra da loja exigir várias etapas, o handler continuará recebendo e respondendo ao HTTP. A decisão de aceitar uma reserva ficará num caso de uso. Essa fronteira permite testar a decisão sem abrir uma porta HTTP, e ainda permite trocar o cliente que chamou a operação.

## Declare o que será compilado

**Arquivo `src/Shop.Api/Shop.Api.csproj`**

```xml
<Project Sdk="Microsoft.NET.Sdk.Web" />
```

O Web SDK dá ao MSBuild as convenções de um projeto web. Ele inclui os arquivos C# da pasta por convenção, disponibiliza as referências compartilhadas do ASP.NET Core e prepara a publicação do executável. O projeto cabe em uma linha porque as opções comuns ficam no arquivo que o MSBuild encontra subindo a partir da pasta do projeto. [Personalização de builds no MSBuild](https://learn.microsoft.com/en-us/visualstudio/msbuild/customize-by-directory?view=visualstudio)

**Arquivo `Directory.Build.props`**

```xml
<Project>
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
    <RestorePackagesWithLockFile>true</RestorePackagesWithLockFile>
    <TreatWarningsAsErrors>true</TreatWarningsAsErrors>
    <ContinuousIntegrationBuild Condition="'$(CI)' == 'true'">true</ContinuousIntegrationBuild>
  </PropertyGroup>
</Project>
```

| Propriedade | Decisão que ela expressa |
| --- | --- |
| `TargetFramework` | Nosso código compila contra as APIs de `.NET 10`. |
| `ImplicitUsings` | O SDK fornece imports comuns. Por isso o arquivo usa `WebApplication` sem declarar todos os namespaces à mão. |
| `Nullable` | O compilador nos ajuda a acompanhar referências que podem conter `null`, importante quando chegam dados incompletos de fora. |
| `RestorePackagesWithLockFile` | O restore registra o grafo de pacotes resolvido para ser reproduzido em outros builds. |
| `TreatWarningsAsErrors` | Um aviso do build pode interromper a compilação. Assim ele precisa ser entendido e resolvido antes de a equipe avançar. |
| `ContinuousIntegrationBuild` | As opções específicas da CI são ativadas quando o ambiente define `CI=true`. |

**Arquivo `Shop.slnx`**

```xml
<Solution>
  <Project Path="src/Shop.Api/Shop.Api.csproj" />
</Solution>
```

A solução é o mapa dos projetos que serão trabalhados em conjunto. Quando tivermos domínio e testes, eles entram nesse mapa. Para executar um único serviço, o Dockerfile aponta diretamente para o projeto da API. Essa distinção é útil em qualquer repositório com vários serviços ou bibliotecas.

**Arquivo `global.json`**

```json
{
  "sdk": { "version": "10.0.405", "rollForward": "latestFeature" }
}
```

`global.json` seleciona o SDK que roda os comandos de desenvolvimento. `latestFeature` permite um SDK instalado compatível a partir da versão solicitada, na mesma linha major/minor. `net10.0` define o alvo de compilação. No Docker, vamos usar uma imagem com o SDK exato desta aula. Essa combinação dá uma referência ao time e deixa explícito qual parte mudar quando precisarmos atualizar o SDK. [Seleção de SDK no .NET](https://learn.microsoft.com/en-us/dotnet/core/tools/global-json)

**Arquivo `Directory.Packages.props`**

```xml
<Project>
  <PropertyGroup>
    <ManagePackageVersionsCentrally>true</ManagePackageVersionsCentrally>
  </PropertyGroup>
</Project>
```

O manifesto acima já prepara a gestão central de versões NuGet. Neste capítulo, nenhuma referência a pacote foi declarada no `.csproj`. Uma entrada nesse manifesto só tem efeito quando um projeto referencia aquele pacote. Por isso a versão mínima que acabamos de escrever reproduz o mesmo build. [Gerenciamento central de pacotes NuGet](https://learn.microsoft.com/en-us/nuget/consume-packages/central-package-management)

**Arquivo `src/Shop.Api/packages.lock.json`**

```json
{
  "version": 2,
  "dependencies": {
    "net10.0": {}
  }
}
```

Esse é o lockfile correspondente ao projeto atual. O grafo NuGet está vazio porque a API usa a plataforma compartilhada do ASP.NET Core. Quando adicionarmos pacotes, o SDK poderá atualizar esse arquivo durante o restore. Num build reprodutível, `--locked-mode` verifica se as dependências correspondem ao que foi registrado. [Restore com lockfile](https://learn.microsoft.com/en-us/nuget/consume-packages/package-references-in-project-files#locking-dependencies)

## Prepare as duas formas de rodar

Use o Dockerfile a seguir para descrever as imagens. Pense em uma **imagem** como um conjunto de arquivos e instruções a partir do qual o Docker inicia um **container**, o ambiente em que o processo vai rodar. Construir a imagem empacota o programa. Subir o serviço inicia o processo que vai responder.

**Arquivo `Dockerfile.api`**

```dockerfile
FROM mcr.microsoft.com/dotnet/sdk:10.0.405 AS source
WORKDIR /src
ENV NUGET_PACKAGES=/src/.nuget/packages
COPY global.json Directory.Build.props Directory.Packages.props ./
COPY src/ src/
RUN dotnet restore src/Shop.Api --locked-mode

FROM source AS development
RUN chown -R "$APP_UID" /src
USER $APP_UID
ENV ASPNETCORE_HTTP_PORTS=8080
CMD ["dotnet", "watch", "--non-interactive", "--project", "src/Shop.Api", "run", "--no-launch-profile"]

FROM source AS build
RUN dotnet publish src/Shop.Api -c Release --no-restore -o /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0.16
WORKDIR /app
COPY --from=build /app ./
USER $APP_UID
ENV ASPNETCORE_HTTP_PORTS=8080
ENTRYPOINT ["dotnet", "Shop.Api.dll"]
```

O estágio `source` junta o SDK, as opções do projeto, os arquivos C# e as dependências. `WORKDIR /src` define a pasta de trabalho dentro da imagem. `COPY` lê os arquivos do contexto enviado pelo Docker, e `RUN dotnet restore` ocorre durante a construção. `NUGET_PACKAGES` guarda os pacotes nessa árvore para que o estágio seguinte possa acessá-los com seu usuário de execução. [Build com múltiplos estágios](https://docs.docker.com/build/building/multi-stage/)

Para editar a aplicação, selecionamos o estágio `development`. Ele mantém o SDK para que `dotnet watch` recompile ou aplique Hot Reload. `chown` permite ao usuário da aplicação escrever em `/src`, inclusive quando o Compose sincroniza um arquivo. `USER $APP_UID` seleciona o usuário sem privilégios das imagens oficiais do .NET. `--no-launch-profile` faz a execução usar a configuração do container em vez de um perfil de inicialização do editor. [Imagens .NET com usuário sem privilégios](https://learn.microsoft.com/en-us/dotnet/core/compatibility/containers/8.0/app-user)

Para testar o artefato que poderemos implantar, usamos o último estágio. `dotnet publish` compila em Release e reúne os arquivos que a execução precisa em `/app`. O último `COPY` traz esse resultado para uma imagem com o runtime ASP.NET Core. O processo começa com `dotnet Shop.Api.dll`. Esse caminho testa uma unidade de entrega que pode ser levada a outro ambiente. O privilégio reduzido, a porta interna e o mesmo runtime declarado fazem parte dessa unidade. [Imagens de containers do .NET](https://learn.microsoft.com/en-us/dotnet/core/docker/container-images)

**Arquivo `.dockerignore`**

```text
.git
.local
.env*
**/bin
**/obj
**/node_modules
**/.output
**/test-results
**/playwright-report
**/.tanstack/
**/.nitro/
```

O Docker envia ao build os arquivos que estão no contexto e passam por esse filtro. Excluir `bin` e `obj` evita levar artefatos compilados em outro ambiente. Excluir `.env*` e `.local` impede que configurações locais sejam copiadas caso apareçam na raiz do laboratório. A configuração de cada ambiente será fornecida quando precisarmos dela. [Contexto de build do Docker](https://docs.docker.com/build/concepts/context/)

**Arquivo `compose.yaml`**

```yaml
name: eshop-livro
services:
  api:
    build:
      context: .
      dockerfile: Dockerfile.api
    ports:
      - 127.0.0.1:${ESHOP_API_PORT:-5214}:8080
```

O Compose sabe como construir e executar o serviço `api`. O Kestrel escuta na porta `8080` dentro do container por causa de `ASPNETCORE_HTTP_PORTS`. A porta publicada no computador é `5214`, com bind na interface de loopback `127.0.0.1`. Assim o cliente local acessa o laboratório, e o processo pode usar a mesma porta interna em qualquer outra instância. A variável `ESHOP_API_PORT` troca a porta do computador se houver outra aplicação usando a padrão. [Publicação de portas no Docker](https://docs.docker.com/engine/network/port-publishing/)

**Arquivo `compose.dev.yaml`**

```yaml
services:
  api:
    build:
      target: development
    environment:
      DOTNET_WATCH_SUPPRESS_STATIC_FILE_HANDLING: 'true'
    develop:
      watch:
        - action: sync
          path: ./src
          target: /src/src
          ignore: ['**/bin/', '**/obj/', '**/*.csproj', '**/packages.lock.json']
        - action: rebuild
          path: ./src
          include: ['**/*.csproj', '**/packages.lock.json']
```

O segundo manifesto complementa o primeiro e seleciona o estágio de desenvolvimento para o mesmo serviço. Quando o Compose Watch detecta um arquivo C# salvo em `./src`, coloca a cópia no caminho correspondente dentro de `/src/src`. Lá, o `dotnet watch` detecta a alteração e decide como aplicá-la. Já uma mudança num `.csproj` ou no lockfile aciona o rebuild, pois pode exigir outro grafo de dependências. Os arquivos gerados pelo build ficam fora da sincronização. O ajuste para arquivos estáticos elimina trabalho do watcher que esta API ainda não usa. [Compose Watch](https://docs.docker.com/compose/how-tos/file-watch/) · [dotnet watch](https://learn.microsoft.com/en-us/dotnet/core/tools/dotnet-watch)

## Observe a primeira requisição

Comece pela imagem de execução. O `-d` deixa o serviço em segundo plano.

```bash
docker compose up --build -d
docker compose ps
docker run --rm --network host --user "$(id -u):$(id -g)" \
  -v "$PWD:/workspace" -w /workspace mcr.microsoft.com/dotnet/sdk:10.0.405 \
  curl -i --retry 15 --retry-all-errors --retry-delay 1 http://127.0.0.1:5214/health/live
```

Depois que a API iniciar, você deve ver `HTTP/1.1 200 OK`, um `Content-Type` que inclui `application/json` e o corpo a seguir. Cabeçalhos como data e tamanho da resposta podem variar.

```json
{"status":"ok"}
```

Siga o caminho da requisição em voz alta. O `curl` envia um `GET` para a porta publicada. O Docker encaminha a conexão para a porta do container. O Kestrel interpreta a mensagem HTTP. O roteamento combina o método e o caminho com o endpoint registrado. A função cria o resultado, e o ASP.NET Core envia o status, os cabeçalhos e o JSON. No banco ainda não há nada para consultar, e o exercício termina quando esse caminho responde da forma que combinamos.

## Guarde o comando, conserve a liberdade de mudar a pergunta

O `curl` da imagem do SDK faz a consulta. Sem `--network host`, o endereço `127.0.0.1` desse cliente aponta para o próprio container dele. Aqui compartilhamos a rede da máquina para alcançar a porta que o Compose publicou. O cliente terá acesso a serviços locais, por isso usamos uma imagem conhecida e reservamos essa opção para as consultas. O `-v` disponibiliza a pasta e `-w` entra nela. Isso fará diferença quando salvarmos respostas em arquivos.

Crie `m` na raiz, ao lado de `compose.yaml`. No ramo `up` deixamos espaço para o preparo do banco que só existirá no capítulo 4.

```bash
#!/usr/bin/env bash
# Balcão · m
set -euo pipefail
cd "$(dirname "$0")"
cmd=${1:?Informe o comando}
shift
work=(--rm --user "$(id -u):$(id -g)" -v "$PWD:/workspace" -w /workspace)
sdk=mcr.microsoft.com/dotnet/sdk:10.0.405
case "$cmd" in
  up)
    if [[ -f scripts/setup-local.sh ]]; then exec bash scripts/setup-local.sh "$@"; fi
    exec docker compose up --build -d "$@" ;;
  down) exec docker compose down "$@" ;;
  curl) exec docker run "${work[@]}" --network host "$sdk" curl "$@" ;;
  *) echo "Comando desconhecido: $cmd" >&2; exit 2 ;;
esac
```

`shift` consome a palavra `curl`. O que resta em `"$@"` chega ao cliente argumento por argumento, inclusive uma URL entre aspas. `exec` devolve ao terminal o resultado do próprio comando. Dê permissão de execução uma vez, abra outro terminal na mesma pasta e faça uma pergunta que ainda não sabemos responder.

```bash
# Balcão · exercício
chmod +x m
./m curl -i http://127.0.0.1:5214/health/live
./m curl -i http://127.0.0.1:5214/api/catalog
```

Se o primeiro endereço devolveu `200` e o segundo `404`, o programa está respondendo. Falta ensinar a ele o que fazer quando alguém pede o catálogo. Você pode repetir `./m up` para construir e iniciar a loja ou `./m down` para pará-la. O arquivo não depende das funções de um terminal anterior.

| Sintoma | Onde começar a verificar |
| --- | --- |
| O cliente não consegue abrir a conexão | Confira `docker compose ps`, a porta publicada e o log da API. |
| O cliente recebe `404` | O servidor respondeu. Confira a URL e as rotas registradas. |
| O cliente recebe `405` | Confira se o caminho suporta o método que o cliente enviou. |
| O cliente recebe `200` com um corpo diferente | Confira a função do endpoint e qual imagem ou processo recebeu a chamada. |

```bash
docker compose logs --tail=40 api
```

Quando precisar depurar outro backend, separe **conectividade**, **roteamento** e **regra de negócio**. A observação que você já tem indica qual arquivo ou processo vale investigar primeiro.

## Exercícios

### 1. Faça o contrato dizer onde a requisição falhou

Antes de rodar cada comando, escreva o status que espera receber.

```bash
./m curl -sS -o /dev/null -w '%{http_code}\n' http://127.0.0.1:5214/health/live
./m curl -sS -o /dev/null -w '%{http_code}\n' http://127.0.0.1:5214/health/ready
./m curl -sS -o /dev/null -w '%{http_code}\n' -X POST http://127.0.0.1:5214/health/live
```

Os resultados de referência são `200`, `404` e `405`. A segunda rota ainda será criada quando a API tiver dependências cuja prontidão precise verificar. A terceira usa um caminho que existe com um método que esse endpoint não aceita. Repita a última chamada com `curl -i -X POST http://127.0.0.1:5214/health/live`. O cabeçalho `Allow: GET` indica o método registrado. [Semântica de HTTP](https://www.rfc-editor.org/rfc/rfc9110.html#section-15.5.6)

### 2. Observe um salvamento chegar ao processo

Pare o container que executa a imagem publicada e suba a versão de desenvolvimento. Mantenha esse terminal aberto.

```bash
docker compose down
docker compose -f compose.yaml -f compose.dev.yaml up --watch --build
```

Em outro terminal, chame a rota para ver o valor inicial. No Zed, troque apenas o literal `"ok"` do handler por `"ativo"` e salve. Aguarde o log do watcher e repita o comando.

```bash
./m curl -fsS http://127.0.0.1:5214/health/live
```

O corpo passa a ser `{"status":"ativo"}`. Você observou o caminho do código-fonte até o comportamento da API. Uma alteração compatível pode ser aplicada por Hot Reload e mudanças estruturais podem exigir uma nova inicialização. A distinção importa quando uma alteração depende de executar o código de startup outra vez. Volte para `"ok"`, salve e confira a resposta original antes de encerrar o modo watch com Ctrl+C.

### 3. Adicione um endpoint que tenha uma responsabilidade clara

Imagine que alguém quer conferir em qual etapa do laboratório está. Essa informação tem outro propósito que o health check. Registre a rota a seguir antes de `app.Run()`.

```csharp
app.MapGet("/about", () => TypedResults.Ok(new
{
    service = "eshop",
    checkpoint = "capitulo-01"
}));
```

Execute um build da imagem publicada. Em seguida, consulte as duas rotas.

```bash
docker compose -f compose.yaml -f compose.dev.yaml down
docker compose up --build -d
./m curl -fsS --retry 15 --retry-all-errors --retry-delay 1 http://127.0.0.1:5214/about
./m curl -fsS http://127.0.0.1:5214/health/live
```

A primeira rota responde com `{"service":"eshop","checkpoint":"capitulo-01"}`. A segunda continua retornando `{"status":"ok"}`. O exercício mostra que cada contrato pode mudar seguindo sua própria responsabilidade. Um cliente de monitoramento pode continuar verificando a rota de saúde mesmo se a informação do laboratório passar a incluir a versão do projeto. Remova o endpoint do exercício e encerre o ambiente com `docker compose down`.

### 4. Desenhe a primeira fatia de outro sistema

Escolha uma agenda de salas, um sistema de créditos ou um projeto seu. Escreva quem usa o sistema, a primeira operação que entrega valor, uma regra que precisa sobreviver à concorrência e o que observaria para verificar a regra. Compare seu desenho com este exemplo.

Em uma agenda, a primeira fatia pode listar horários disponíveis. A resposta já ajuda o usuário a escolher. Ao acrescentar a reserva, duas pessoas podem escolher o mesmo horário a partir de consultas feitas antes de qualquer uma confirmar. O teste útil cria duas operações concorrentes e verifica o estado final da agenda, além dos status de resposta. Essa é a mesma pergunta que faremos ao estoque. O passo seguinte será escolher onde a decisão de confirmar é feita e como duas chamadas passam por ela sem violar a regra.

## Confira e guarde

Ao final deste capítulo, você consegue explicar quem deve garantir a última unidade, partir de uma pasta vazia e observar a API responder. Consegue também distinguir uma falha de conexão de uma rota ausente e acompanhar o efeito de salvar uma linha de C#. Use esses mesmos critérios quando abrir um projeto novo. Eles fornecem uma base que você pode testar e estender em pequenos passos.

A aula termina com apenas `GET /health/live`. Na próxima etapa, vamos organizar o ambiente de trabalho e aprofundar o ciclo de build e execução que usaremos para implementar o catálogo.

[Voltar ao sumário](Sum%C3%A1rio.md) · [Próximo capítulo: Do código ao container](02%20-%20Do%20codigo%20ao%20container.md)
