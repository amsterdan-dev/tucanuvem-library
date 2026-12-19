# 2. Do código ao container

## Mapa do capítulo

- Separar o que a máquina do desenvolvedor, o SDK e o runtime precisam fazer.
- Acompanhar o código por `restore`, `build`, `publish` e execução, identificando o que cada etapa lê e escreve.
- Ler a configuração efetiva do Compose e entender por que a mesma API roda de duas formas.
- Observar quando o Compose sincroniza arquivos e quando reconstrói a imagem e recria o container.
- Diagnosticar uma falha de build e decidir como manter o ambiente reproduzível em outros projetos.

## O ambiente também faz parte do projeto

No capítulo 1, a loja respondeu `GET /health/live`. Imagine que esse código funciona na sua máquina e falha no primeiro dia de uma colega. O arquivo C# pode ser idêntico, enquanto o SDK, os pacotes, as configurações e as portas disponíveis são diferentes. Antes de incluir uma regra de catálogo, vamos fazer o ambiente dizer o que espera e onde algo quebrou.

Continue na mesma pasta em que você construiu o primeiro capítulo. `src/Shop.Api/Program.cs` deve responder `{"status":"ok"}`, com os endpoints dos exercícios removidos. Os exercícios deste capítulo são temporários. Ao final, teremos a mesma API e saberemos como reproduzir o caminho até ela.

O editor salva os arquivos, o terminal chama o Docker e o Compose coordena o build e a execução. O SDK .NET fica na imagem usada para compilar. O usuário precisa ter acesso ao Docker Engine, ao Compose e a um cliente HTTP como `curl`. A API só precisa de C# e ASP.NET Core nesta etapa. Assim, a preparação continua a mesma mesmo que cada pessoa use um editor diferente.

`global.json` orienta a escolha do SDK pelo `dotnet` quando o comando parte da raiz. A tag `sdk:10.0.405` do Dockerfile fornece essa versão no laboratório. `net10.0`, em `Directory.Build.props`, define a plataforma para a qual compilamos. Já `aspnet:10.0.16` fornece o runtime e o framework compartilhado do ASP.NET Core para executar a publicação. Esses números descrevem componentes com funções distintas. Confirme cada um na etapa que o usa. [Seleção do SDK](https://learn.microsoft.com/en-us/dotnet/core/tools/global-json) · [Imagens de container do .NET](https://learn.microsoft.com/en-us/dotnet/core/docker/container-images)

Essa separação vale em outras stacks. Pergunte o que precisa estar disponível para **editar**, para **construir** e para **executar**. Uma etapa de build pode precisar de um compilador, um gerador ou um gerenciador de pacotes. O ambiente que atende a requisição pode precisar somente dos arquivos gerados e de um runtime. A imagem de cada etapa expressa essa decisão.

## Siga o C# do restore até a execução

| Etapa | O que acontece no nosso projeto | O que você pode observar |
| --- | --- | --- |
| `restore` | O NuGet resolve as dependências declaradas, verifica o lockfile em modo bloqueado e gera os dados de que o MSBuild precisa. | `src/Shop.Api/obj/project.assets.json` passa a existir. |
| `build` | O MSBuild aplica as opções do projeto. O compilador verifica os tipos e transforma o C# em código intermediário, conhecido como IL, e metadados. | `src/Shop.Api/bin/Debug/net10.0/Shop.Api.dll` no build Debug do exercício. |
| `publish` | O SDK prepara uma pasta com o assembly, as dependências necessárias e a configuração usada para executar a aplicação. | O Dockerfile publica em `/app` no estágio `build` e copia o resultado para a imagem final. |
| `dotnet Shop.Api.dll` | O host localiza o runtime e carrega o assembly. O runtime compila métodos para código de máquina conforme são necessários. O código de inicialização acaba colocando o Kestrel em escuta. | `docker compose logs api` mostra o endereço de escuta e `curl` observa a resposta. |

`packages.lock.json` é o registro do grafo de pacotes que pode ser versionado. `obj/project.assets.json` é produzido no restore para o build atual e pode incluir caminhos do ambiente que restaurou. Mesmo com o grafo NuGet vazio deste capítulo, o SDK precisa dessa informação para compilar. `dotnet build`, `dotnet run` e `dotnet publish` podem fazer restore implicitamente. Usamos `--locked-mode` no restore do Dockerfile e `--no-restore` no publish para que a validação do lockfile aconteça numa etapa explícita. [dotnet restore](https://learn.microsoft.com/en-us/dotnet/core/tools/dotnet-restore) · [dotnet build](https://learn.microsoft.com/en-us/dotnet/core/tools/dotnet-build)

`dotnet run` é conveniente para programar. Ele constrói, se necessário, e inicia a aplicação a partir do projeto. Na imagem final, `dotnet Shop.Api.dll` parte dos arquivos já publicados. O `.deps.json` descreve dependências do aplicativo, e o `.runtimeconfig.json` informa ao host os frameworks esperados e opções do runtime. A nossa publicação é **framework-dependent**. O runtime vem da imagem `aspnet`, enquanto a publicação fornece os arquivos da loja. Isso permite atualizar e verificar a imagem de execução como um artefato distinto do SDK. [dotnet publish](https://learn.microsoft.com/en-us/dotnet/core/tools/dotnet-publish) · [Modos de publicação](https://learn.microsoft.com/en-us/dotnet/core/deploying/) · [Execução gerenciada](https://learn.microsoft.com/en-us/dotnet/standard/managed-execution-process)

O Docker também tem um build. Nele, cada `RUN` executa uma instrução durante a construção da imagem. Um `docker compose build api` que passa só indica que a imagem foi construída. `docker compose up` inicia o processo a partir de uma imagem, e a requisição confirma que ele consegue atender ao contrato. Essa diferença ajuda a localizar a falha antes de começar a editar código ou configuração.

O Dockerfile atual copia `src/` antes do restore. Portanto, uma mudança em `Program.cs` pode invalidar a camada do `COPY` e levar o Docker a rodar o restore outra vez quando a imagem for construída. O custo é pequeno nesta etapa. Quando houver muitos projetos e pacotes, poderemos copiar primeiro os `.csproj`, lockfiles e manifests necessários para restaurar, e só depois os fontes. Essa mudança precisa preservar a estrutura relativa dos projetos. Medir o custo do build indica quando a reorganização vale a pena. [Invalidação do cache de build](https://docs.docker.com/build/cache/invalidation/)

## Leia o que o Compose vai executar

O Dockerfile informa como construir uma imagem e qual processo ela inicia por padrão. O Compose escolhe a imagem ou o estágio, publica portas e configura o serviço. O comando `config` mostra o resultado já combinado. Rode os dois comandos antes de iniciar o ambiente.

```bash
docker compose config
docker compose -f compose.yaml -f compose.dev.yaml config
```

Nos dois casos, `api` aponta para `Dockerfile.api` e publica a porta do container no computador. Na segunda saída, `build.target` tem o valor `development` e aparece `develop.watch`. O serviço continua sendo `api`. A porta do Kestrel continua sendo `8080` dentro do container. Quem chama do computador usa a porta publicada. Para usar outra porta local, altere `ESHOP_API_PORT` e use o mesmo número ao chamar `curl`. [Combinação de arquivos Compose](https://docs.docker.com/compose/how-tos/multiple-compose-files/merge/) · [Publicação de portas](https://docs.docker.com/engine/network/port-publishing/)

Uma imagem é a base a partir da qual o container é criado. O container carrega as configurações daquela execução e tem sua própria camada gravável. No laboratório de desenvolvimento, o Compose observa os arquivos no computador. Uma edição em `.cs` entra na camada gravável do container por `sync`. O `dotnet watch` lá dentro observa a cópia e aplica Hot Reload se a edição for compatível, ou reinicia o processo se a alteração exigir. A imagem de origem continua igual. Alterar um `.csproj` ou `packages.lock.json` cai na regra `rebuild`, que constrói outra imagem e substitui o container do serviço. As regras atuais observam `src/`. Para aplicar mudanças em arquivos da raiz, como `global.json`, encerre o modo watch e suba com `--build`. [Compose Watch](https://docs.docker.com/compose/how-tos/file-watch/) · [dotnet watch](https://learn.microsoft.com/en-us/dotnet/core/tools/dotnet-watch)

Manter a execução publicada separada do watch permite duas verificações. No desenvolvimento, queremos encurtar o caminho entre uma edição e sua resposta. Na execução publicada, queremos saber exatamente o que foi entregue. Num projeto de equipe, podemos construir a imagem uma vez, testar aquele artefato e promover o mesmo digest para outro ambiente. Os valores de configuração usados ao iniciar o processo podem variar por ambiente. Neste capítulo vamos apenas comparar as duas formas na sua máquina.

## Exercícios

### 1. Descubra o que existe entre o C# e o programa publicado

Execute os comandos a seguir a partir da raiz da loja. `compose run` cria um container para um comando pontual. `--build` atualiza a imagem que será usada. `--rm` remove o container ao terminar e `--no-deps` dispensa a inicialização de outros serviços. A porta da API só será publicada quando subirmos o serviço. [docker compose run](https://docs.docker.com/reference/cli/docker/compose/run/)

```bash
docker compose -p eshop-livro-sdk -f compose.yaml -f compose.dev.yaml \
  run --rm --no-deps --build api sh -ec '
    dotnet --version
    mv src/Shop.Api/obj /tmp/shop-obj-original
    if dotnet build src/Shop.Api --no-restore; then
      echo "O build deveria exigir os dados do restore."
      exit 1
    fi
    dotnet restore src/Shop.Api --locked-mode
    test -f src/Shop.Api/obj/project.assets.json
    dotnet build src/Shop.Api -c Debug --no-restore
    test -f src/Shop.Api/bin/Debug/net10.0/Shop.Api.dll
    dotnet publish src/Shop.Api -c Release --no-restore -o /tmp/shop-publicada
    ls -1 /tmp/shop-publicada
  '
```

Você verá a versão do SDK, `10.0.405`, e uma falha esperada na primeira tentativa de build, `NETSDK1004`, porque falta o arquivo de assets. As etapas seguintes terminam com sucesso. Procure `Shop.Api.dll`, `Shop.Api.deps.json` e `Shop.Api.runtimeconfig.json` na listagem da publicação. A pasta `obj` foi movida dentro do container temporário para mostrar o que o restore fornece. O código na sua máquina permanece no lugar.

Agora confira a imagem final. Substituímos seu `ENTRYPOINT` por `sh` para inspecionar o ambiente e os arquivos. Esse comando usa o projeto Compose principal. O exercício do SDK acima usa o projeto separado `eshop-livro-sdk`.

```bash
docker compose run --rm --no-deps --build --entrypoint sh api -ec '
  dotnet --list-runtimes
  test -z "$(dotnet --list-sdks)"
  ls -1 /app
'
```

A saída inclui `Microsoft.AspNetCore.App 10.0.16` e os arquivos publicados em `/app`. O `test` passa porque o runtime consegue servir a aplicação com o SDK ausente. Em outro projeto, esse teste ajuda a verificar se a imagem final carregou as ferramentas que você pretendia usar apenas durante o build.

### 2. Compare uma edição sincronizada com uma nova publicação

Antes de salvar, desenhe duas colunas, uma para a porta `5214` e outra para `5215`. Qual delas vai exibir a nova mensagem primeiro? Faça as consultas em outro terminal na pasta da loja. O `./m curl` usa o endereço que você passar. Se o texto mudar nas duas portas, confira se os dois endereços realmente apontam para processos distintos.

Os exemplos usam `5214` para a publicação e `5215` para o desenvolvimento. Se uma estiver ocupada, escolha outra porta local e use-a em todo o exercício. Suba a versão publicada no primeiro terminal.

```bash
docker compose up --build -d
./m curl -fsS --retry 15 --retry-all-errors --retry-delay 1 http://127.0.0.1:5214/health/live
```

Em outro terminal, suba o ambiente de desenvolvimento e deixe-o exibindo os logs. `-p` dá um nome diferente ao projeto Compose, permitindo manter os dois ambientes ao mesmo tempo.

```bash
ESHOP_API_PORT=5215 docker compose -p eshop-livro-dev -f compose.yaml -f compose.dev.yaml \
  up --watch --build
```

Com os dois ambientes respondendo, abra um terceiro terminal e registre o ID do container de desenvolvimento. Todas as chamadas usam o mesmo nome de projeto.

```bash
dev_container=$(docker compose -p eshop-livro-dev -f compose.yaml -f compose.dev.yaml ps -q api)
./m curl -fsS --retry 15 --retry-all-errors --retry-delay 1 http://127.0.0.1:5215/health/live
```

Em `Program.cs`, mude `status = "ok"` para `status = "em-edicao"` e salve. Aguarde o log do watcher. Volte ao terceiro terminal e compare.

```bash
./m curl -fsS http://127.0.0.1:5215/health/live
./m curl -fsS http://127.0.0.1:5214/health/live
test "$dev_container" = "$(docker compose -p eshop-livro-dev -f compose.yaml -f compose.dev.yaml ps -q api)"
```

A primeira resposta deve ser `{"status":"em-edicao"}`. A segunda continua em `{"status":"ok"}`. O `test` passa sem imprimir nada, pois o container de desenvolvimento foi mantido. O log do `dotnet watch` permite observar se o processo aplicou Hot Reload. O ID do container responde a outra pergunta. Mesmo que o watcher reinicie o processo, o container pode continuar sendo o mesmo.

Agora troque o conteúdo temporário de `src/Shop.Api/Shop.Api.csproj` pelo XML abaixo. O título do assembly é uma mudança pequena que nos deixa observar um arquivo de projeto passar pela regra `rebuild`.

```xml
<Project Sdk="Microsoft.NET.Sdk.Web">
  <PropertyGroup>
    <AssemblyTitle>Shop.Api.Laboratorio</AssemblyTitle>
  </PropertyGroup>
</Project>
```

Espere o rebuild e a volta do serviço na porta `5215`. Compare os IDs e as respostas outra vez.

```bash
./m curl -fsS --retry 15 --retry-all-errors --retry-delay 1 http://127.0.0.1:5215/health/live
test "$dev_container" != "$(docker compose -p eshop-livro-dev -f compose.yaml -f compose.dev.yaml ps -q api)"
./m curl -fsS http://127.0.0.1:5214/health/live
```

O ID do desenvolvimento mudou, enquanto o serviço na porta `5214` continua com `{"status":"ok"}`. Para tornar a edição visível na porta publicada, construa a imagem final e suba o serviço de novo.

```bash
docker compose up --build -d
./m curl -fsS --retry 15 --retry-all-errors --retry-delay 1 http://127.0.0.1:5214/health/live
```

Agora a publicação responde `{"status":"em-edicao"}`. Volte `Program.cs` para `"ok"` e `Shop.Api.csproj` para `<Project Sdk="Microsoft.NET.Sdk.Web" />`. Encerre o watch com Ctrl+C no terminal onde o iniciou e limpe os dois ambientes.

```bash
docker compose -p eshop-livro-dev -f compose.yaml -f compose.dev.yaml down
docker compose down
```

### 3. Veja o que acontece quando o projeto e o lockfile divergem

Imagine que alguém incluiu uma dependência no projeto e esqueceu de atualizar o lockfile. Vamos simular essa mudança em um container temporário. O `.csproj` passa a declarar `Humanizer.Core`, enquanto o lockfile continua registrando um grafo vazio. Usamos `VersionOverride` para indicar uma versão excepcional só neste projeto, pois o projeto usa o gerenciamento central de versões. Quando a loja adotar uma dependência de verdade, a versão irá no `Directory.Packages.props`. [Gerenciamento central de pacotes NuGet](https://learn.microsoft.com/en-us/nuget/consume-packages/central-package-management)

```bash
docker compose -p eshop-livro-sdk -f compose.yaml -f compose.dev.yaml \
  run --rm --no-deps --build api sh -ec '
    project=src/Shop.Api/Shop.Api.csproj
    cp "$project" /tmp/shop-project-original.csproj
    cat > "$project" <<EOF
<Project Sdk="Microsoft.NET.Sdk.Web">
  <ItemGroup>
    <PackageReference Include="Humanizer.Core" VersionOverride="2.14.1" />
  </ItemGroup>
</Project>
EOF
    if dotnet restore src/Shop.Api --locked-mode; then
      echo "O restore deveria rejeitar a nova dependência."
      exit 1
    fi
    cp /tmp/shop-project-original.csproj "$project"
    dotnet restore src/Shop.Api --locked-mode
  '
docker compose -p eshop-livro-sdk -f compose.yaml -f compose.dev.yaml down
```

O primeiro restore mostra `NU1004` e indica que as referências do projeto diferem das registradas no lockfile. Depois que o `.csproj` original volta ao lugar, o mesmo comando passa. A falha ocorreu na resolução de dependências, antes de compilar o C# ou iniciar o Kestrel.

Em uma mudança real de dependências, atualize o lockfile com um restore normal e inclua a atualização junto com a mudança do projeto na revisão. Use o modo bloqueado na automação para exigir que os dois continuem coerentes. [Lockfiles do NuGet](https://learn.microsoft.com/en-us/nuget/consume-packages/package-references-in-project-files#locking-dependencies)

### 4. Escolha o que o time precisa observar

Imagine um serviço de agenda que roda no computador de cada desenvolvedor, num servidor de CI e num ambiente de teste. Uma versão nova compila na CI, mas o `curl` do ambiente de teste continua mostrando a resposta anterior. Antes de olhar o código da agenda, escreva o que verificaria para saber se a imagem nova foi construída, se aquela imagem foi usada na execução e se a requisição chegou à instância esperada.

Uma resposta possível é registrar o digest da imagem criada pela CI, comparar com a imagem dos containers que receberam a implantação e verificar a resposta e o log de uma requisição à instância correta. A primeira verificação fala sobre **o que foi construído**, a segunda sobre **o que foi iniciado**, e a terceira sobre **o que atendeu à chamada**. Cada uma descarta uma causa com uma evidência diferente. Esse raciocínio serve mesmo que a agenda tenha sido escrita em Go ou JavaScript.

## Confira e guarde

Suba novamente a loja com `docker compose up --build -d`. Confira que `GET /health/live` volta a responder `{"status":"ok"}` e encerre com `docker compose down`. Ao final, você deve conseguir apontar os arquivos que ligam o restore ao build, os artefatos que ligam a publicação à execução e a regra que o Compose aplica quando você altera um arquivo de projeto. No próximo capítulo usaremos esse ciclo para crescer a loja com um catálogo em memória e testes para suas primeiras regras.

[Voltar ao capítulo 1](01%20-%20Do%20Circula%20a%20primeira%20resposta.md) · [Sumário](Sum%C3%A1rio.md) · [Próximo capítulo · Catálogo em memória](03%20-%20Catalogo%20em%20memoria.md)
