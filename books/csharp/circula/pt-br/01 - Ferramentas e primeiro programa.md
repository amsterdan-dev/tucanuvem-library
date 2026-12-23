# 1. Do editor ao primeiro executável

A bibliotecária acabou de receber dois exemplares. Antes de construir a tela que vai mostrar os dois, vamos fazer o computador escrever o nome da biblioteca. Essa primeira linha responde a uma pergunta bem prática. Se você mudar o texto no editor, quem verá a mudança e qual programa terá de rodar de novo?

## Mapa do capítulo

- Preparar uma bancada com Docker e distinguir editor, SDK e runtime.
- Criar a solução e executar o primeiro programa do Circula.
- Seguir o código e os arquivos gerados durante restore, build e execução.
- Ler um diagnóstico do compilador e identificar qual arquivo precisa de correção.
- Escrever um atalho para a rotina e continuar usando qualquer comando do SDK.

## O programa que vamos construir

Uma biblioteca de bairro quer acompanhar seus exemplares físicos. Quando alguém leva um livro, a bibliotecária precisa saber qual exemplar saiu e impedir que outra pessoa o retire ao mesmo tempo. Quando ele volta, o exemplar deve ficar disponível de novo. Vamos chamar o sistema de **Circula**.

Nesta primeira etapa o Circula roda no terminal. O console permite observar tipos, estado e regras com poucas peças. A mesma regra de empréstimo chegará à API e depois ao PostgreSQL. Guarde uma pergunta para cada etapa. Se duas pessoas pedirem a última cópia, em que linha o programa decide quem vai levá-la? Hoje só vamos pôr o programa de pé. No capítulo 3, os pedidos chegarão em sequência. No 15, virão de dois servidores.

## A primeira decisão é onde o programa roda

Imagine que uma colega entre no projeto amanhã. Ela deve conseguir executar seu primeiro programa sem descobrir qual versão de C# você tem no computador. Vamos guardar essa escolha junto com o código.

Na máquina, use um editor de texto, um terminal e [Docker com Compose](https://docs.docker.com/compose/install/) configurado para containers Linux. O Zed é uma opção. Git é útil para guardar versões. A primeira execução precisa de internet para baixar imagens, ferramentas e pacotes. O SDK, o Bash e as demais ferramentas do livro ficam na imagem. Os poucos comandos da máquina usam sintaxe de terminal compatível com Bash, como o do Linux, macOS ou WSL com integração do Docker.

**Máquina** significa o terminal do computador. Crie uma pasta vazia fora do acervo e abra essa pasta no editor.

```bash
# Máquina
docker version
docker compose version
mkdir circula
cd circula
mkdir dev
```

Confira se `docker version` mostra o cliente e o servidor. Se aparecer apenas o cliente, leia a mensagem seguinte. Se o serviço estiver parado, inicie o Docker. Se a mensagem indicar `permission denied` ao acessar o socket, confira com quem administra a máquina se seu usuário tem acesso ao Docker. Repita `docker version` e só prossiga quando também aparecer a seção do servidor. Use Compose v2 ou posterior com `docker compose`.

## Monte a bancada

**Arquivo** indica que você deve criar ou substituir o arquivo inteiro no editor. Crie as pastas intermediárias quando necessário. Todos os caminhos partem de `circula/`.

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

As duas linhas que começam com `USER` e `ENTRYPOINT` fazem os comandos usarem um usuário sem privilégios e criam sua pasta pessoal quando o volume está vazio. Uma **imagem** é o modelo que reúne as ferramentas. O **container** é uma instância que podemos iniciar e parar. O SDK inclui o compilador C#, o MSBuild e a linha de comando `dotnet`. O runtime executa os binários. O restante da imagem permite fazer chamadas HTTP, examinar JSON, emitir um certificado de laboratório e executar a conferência editorial. Já deixamos o monitor de arquivos configurado para detectar gravações do editor.

O arquivo seguinte descreve o serviço `dev`. O comando `sleep infinity` só mantém o container disponível para que possamos abrir vários terminais nele. A porta 5086 será usada pela API no capítulo 8. O nome `circula` identifica o conjunto de serviços, rede e volumes. Se estiver trabalhando com duas cópias ao mesmo tempo, escolha um `COMPOSE_PROJECT_NAME` e uma `CIRCULA_HTTP_PORT` diferentes no `.env` de cada pasta.

**Arquivo `compose.yaml`**

```yaml
name: circula
services:
  dev:
    build: ./dev
    init: true
    user: "${DEV_UID:-1000}:${DEV_GID:-1000}"
    volumes:
      - .:/work
      - dev-home:/state
    ports:
      - "127.0.0.1:${CIRCULA_HTTP_PORT:-5086}:5086"

volumes:
  dev-home:
```

Antes de começar, localize os dois caminhos na seção `volumes`.

| Caminho dentro de `dev` | O que aparece ali | O que acontece ao recriar o container |
| --- | --- | --- |
| `/work` | Sua pasta atual, montada com permissão de escrita | O editor continua vendo os mesmos arquivos |
| `/state` | Um volume do Docker, com a pasta do usuário do SDK, pacotes e dados locais de autenticação | O Compose reutiliza o volume do mesmo projeto |

Em Linux, confira `id -u` e `id -g` na máquina. O processo cria arquivos como usuário 1000 e grupo 1000 por padrão. Se seus números forem outros, crie `.env` ao lado de `compose.yaml` com `DEV_UID=` e `DEV_GID=` em linhas separadas, cada um seguido do número correspondente. No Docker Desktop, comece com o padrão. Se outro programa já usa a porta 5086, inclua `CIRCULA_HTTP_PORT=5089` no mesmo arquivo. Isso muda apenas a porta do computador.

```bash
# Máquina
docker compose up -d --build dev
docker compose exec dev bash
```

O primeiro comando constrói a imagem e inicia o serviço em segundo plano. O segundo abre o Bash dentro do container já iniciado. A partir daqui **dev** é esse terminal. Confirme a pasta e a versão antes de criar qualquer projeto.

```bash
# dev
pwd
test -w /work && echo "Pasta gravável"
dotnet --version
dotnet --list-sdks
dotnet --list-runtimes
```

Espere `/work`, `Pasta gravável` e `10.0.405`. Se a pasta não for gravável, confira o usuário e o compartilhamento da pasta com o Docker. Ajuste o `.env` na máquina e recrie `dev` com `docker compose up -d --force-recreate dev`. Evite desenvolver como administrador.

## Como ler os comandos daqui em diante

- **Máquina** controla os serviços. Abra esse terminal na pasta que contém `compose.yaml`.
- **dev** compila, executa os testes e faz os pedidos HTTP. Para abrir outro terminal no mesmo container, repita `docker compose exec dev bash` na máquina. A e B são sessões diferentes. Um `export` em A fica só em A e nos programas que ela iniciar.
- **psql A** e **psql B** serão duas conexões SQL no capítulo 13. Cole o SQL só depois de abrir a conexão indicada.

Para sair de uma sessão, use `exit`. Na máquina, `docker compose stop` para os serviços. Volte com `docker compose up -d` e abra novamente o Bash. `docker compose down` remove os containers e a rede do projeto e preserva os volumes. Acrescentar `--volumes` também apaga os dados desses volumes, inclusive o banco que criaremos mais tarde.

## Inicie a solução

No Bash de `dev`, confirme `pwd` igual a `/work`. Estamos na pasta criada na máquina. Depois de rodar este bloco, procure `Circula.slnx` no editor.

```bash
# dev
dotnet new globaljson --sdk-version 10.0.405 --roll-forward latestFeature
dotnet --version
dotnet new sln --name Circula
dotnet new gitignore
printf '\n# Saídas locais dos laboratórios\n/lote-invalido.txt\n/circula-migrate.sql\n.env\n.env.*\n*.key\n*.pfx\n__pycache__/\n/laboratorio/keycloak/issuer.crt\n/etapas/\n' >> .gitignore
dotnet new console --framework net10.0 --output src/Circula.Cli
dotnet sln Circula.slnx add src/Circula.Cli/Circula.Cli.csproj
```

O comando `dotnet new gitignore` cria uma lista de arquivos que o Git deve deixar de fora quando você adicionar trabalho novo. O `printf` acrescenta os nomes de arquivos locais que vamos gerar, como o lote de teste e o script de banco. O sinal `>>` conserva a lista inicial. Se você usar Git, confira o que entrou no commit. A lista não protege um arquivo que já estava no histórico.

A solução `Circula.slnx` agrupa projetos. O `.csproj` de cada projeto contém o framework de destino, referências e opções de compilação. A solução ajuda a compilar e testar o conjunto. A execução seleciona o projeto executável. O `global.json` pede o SDK 10.0.405 ou uma versão disponível compatível no mesmo nível major/minor. O `net10.0` é o alvo do projeto e controla as APIs que o compilador disponibiliza.

No editor, abra `src/Circula.Cli/Program.cs` e substitua o conteúdo inicial. O terminal continua em `/work`.

**Arquivo `src/Circula.Cli/Program.cs`**

```csharp
Console.WriteLine("Circula — biblioteca de bairro");
Console.WriteLine("Acompanhe seus exemplares e empréstimos.");
```

```bash
# dev
dotnet build Circula.slnx
dotnet run --project src/Circula.Cli --no-build
```

Na primeira execução, o SDK pode avisar `An issue was encountered verifying workloads`. Esse aviso apareceu durante o ensaio desta edição. O Circula usa os componentes do SDK base. Confira o fim do build, o código de saída e as duas linhas do programa antes de prosseguir. Se o build falhar, leia o primeiro erro. Não é necessário instalar workloads adicionais no computador.

## O editor também pode entrar no container

O terminal basta para acompanhar o livro. Se quiser sugestões de código e navegação sem instalar o SDK na máquina, use um editor com suporte a Dev Containers e Docker Compose. Este arquivo é opcional.

**Arquivo `.devcontainer/devcontainer.json`**

```json
{
  "name": "Circula",
  "dockerComposeFile": "../compose.yaml",
  "service": "dev",
  "runServices": ["dev"],
  "workspaceFolder": "/work",
  "overrideCommand": false,
  "updateRemoteUserUID": false,
  "shutdownAction": "none",
  "customizations": {
    "zed": { "extensions": ["csharp"] },
    "vscode": { "extensions": ["ms-dotnettools.csharp"] }
  }
}
```

Escolha abrir a pasta no container no seu editor. A extensão C# deve rodar no ambiente remoto. Confira `pwd` e `dotnet --version` no terminal integrado. Se o editor iniciar outro projeto Compose ou disputar a porta com o ambiente que já está rodando, feche a sessão remota e retome os terminais do livro. Para depurar com uma extensão compatível, ponha um ponto de interrupção em `RegisterAsync` no capítulo 9A, anexe ao processo `Circula.Api` dentro de `dev` e envie o cadastro em B. Todos os exemplos funcionam com um editor de texto simples.

[Dev Containers no Zed](https://zed.dev/docs/dev-containers) · [Compose no VS Code](https://code.visualstudio.com/docs/devcontainers/create-dev-container) · [Montagens de pastas](https://docs.docker.com/engine/storage/bind-mounts/)

## O que o SDK lê

Abra `src/Circula.Cli/Circula.Cli.csproj` no editor. O template gera um projeto no formato SDK. A primeira linha declara `Microsoft.NET.Sdk`, que fornece regras para encontrar os arquivos C# da pasta, compilar, copiar os artefatos e incluir as bibliotecas de referência. Observe estas propriedades no arquivo gerado.

| Propriedade | Efeito |
| --- | --- |
| `OutputType` com valor `Exe` | O compilador procura um ponto de entrada no programa. |
| `TargetFramework` com valor `net10.0` | O projeto compila contra as APIs disponibilizadas para .NET 10. |
| `ImplicitUsings` com valor `enable` | O SDK disponibiliza namespaces comuns. É por isso que `Console` funciona aqui sem escrever `using System;`. |
| `Nullable` com valor `enable` | Ativa a análise de referências possivelmente nulas. Vamos observá-la no capítulo de domínio. |

O `global.json` escolhe o SDK que executará os comandos, enquanto `TargetFramework` escolhe as APIs vistas pelo projeto durante a compilação. A solução agrupa projetos. O build do projeto também pode ser invocado diretamente.

## Siga os arquivos que aparecem

```bash
# dev
dotnet restore Circula.slnx
ls src/Circula.Cli/obj/project.assets.json
dotnet build Circula.slnx --no-restore
ls src/Circula.Cli/bin/Debug/net10.0/
dotnet src/Circula.Cli/bin/Debug/net10.0/Circula.Cli.dll
```

1. **Restore.** O SDK resolve o grafo de dependências. O resultado aparece em `obj/project.assets.json`. Nos primeiros capítulos usamos a biblioteca base, e mais tarde o mesmo passo resolve pacotes NuGet para os testes e a API.
2. **Build.** O MSBuild aciona o compilador C#. Ele verifica a sintaxe e os tipos, depois gera IL (*Intermediate Language*) e metadados na assembly `Circula.Cli.dll`. Os metadados descrevem coisas como os métodos e tipos do programa. O arquivo `.pdb` relaciona esse código a lugares no texto-fonte para a depuração. O `runtimeconfig.json` indica o framework necessário para rodar, e o `deps.json` descreve as dependências usadas.
3. **Execução.** `dotnet` carrega a assembly com um runtime compatível e invoca o ponto de entrada. O compilador criou esse ponto de entrada a partir das instruções do topo de `Program.cs`. Na execução habitual, o JIT traduz métodos para código de máquina conforme necessário. `Console.WriteLine` escreve na saída padrão do processo.

`dotnet build` normalmente faz restore primeiro. `dotnet run --project ...` normalmente compila e executa. Com `--no-build`, ele usa o resultado do último build. O comando com o caminho da DLL usa diretamente aquele artefato. [dotnet build](https://learn.microsoft.com/en-us/dotnet/core/tools/dotnet-build) · [dotnet run](https://learn.microsoft.com/en-us/dotnet/core/tools/dotnet-run)

## Confira e experimente

Compare as duas últimas linhas do terminal com o texto do programa.

```text
Circula — biblioteca de bairro
Acompanhe seus exemplares e empréstimos.
```

Troque `Acompanhe` por `Confira` e salve. Antes de rodar, aposte qual palavra aparecerá em cada chamada.

```bash
# dev
dotnet run --project src/Circula.Cli --no-build
dotnet run --project src/Circula.Cli
```

A primeira chamada ainda mostra `Acompanhe`. A segunda compila o arquivo salvo e mostra `Confira`. Se ambas exibiram o texto antigo, confira o caminho e se o editor salvou a alteração.

Depois tire o ponto e vírgula de uma instrução e rode o build. Leia primeiro o caminho, a linha e a coluna. O diagnóstico `CS1002` indica que o compilador esperava um ponto e vírgula. Comece pelo primeiro diagnóstico, pois uma falha de sintaxe pode causar mensagens adicionais na sequência. Recoloque o ponto e vírgula antes de continuar.

## Da primeira execução ao primeiro atalho

Você quer descobrir se o programa compila. Para responder a essa pergunta, já sabe digitar `dotnet build Circula.slnx` em **dev**. Agora abra outro terminal na **máquina**, na pasta do projeto. Experimente chamar o SDK sem entrar no Bash.

```bash
# Máquina
docker compose exec dev dotnet --version
docker compose exec dev dotnet build Circula.slnx
docker compose exec dev dotnet run --project src/Circula.Cli --
```

Leia a primeira linha em duas partes. `docker compose exec dev` escolhe **onde** o processo começa. `dotnet --version` diz **o que** executar ali. A versão deve ser a mesma que você leu em `/work`. Na terceira linha, `--` separa as opções de `dotnet run` dos argumentos que vão para o seu programa. Por enquanto, a lista está vazia.

Há mais duas operações que vamos repetir. Guarde estas linhas para o fim da sessão e para a volta ao trabalho, respectivamente.

```bash
# Máquina
docker compose down
docker compose up -d --build --wait
```

`down` encerra inclusive os terminais de `dev`. `up` sem nome de serviço inicia todos os serviços do arquivo principal. Hoje só existe `dev`. `--build` atualiza a imagem quando necessário, `-d` libera o terminal e `--wait` espera os serviços estarem em execução ou saudáveis, conforme a configuração de cada um.

### Escreva o atalho junto com o projeto

Qual parte você quer lembrar quando consultar um exemplo de .NET amanhã? Vamos manter o comando do SDK disponível por inteiro e dar nomes curtos às tarefas que já sabemos fazer. O script `m` fica ao lado de `compose.yaml`. Quem recebe o projeto recebe os mesmos atalhos, sem configurar o próprio terminal.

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
    build)  dev dotnet build Circula.slnx "$@" ;;
    cli)    dev dotnet run --project src/Circula.Cli -- "$@" ;;
    help|-h|--help)
        cat <<'HELP'
Uso: ./m comando [argumentos]
  up | down | shell       Iniciar, encerrar ou abrir o Bash em dev
  dotnet [argumentos]     Usar a CLI do .NET em /work
  build [opções]          Compilar a solução
  cli [argumentos]        Executar o programa de console
HELP
        ;;
    *) echo "Comando desconhecido: $acao. Consulte ./m help" >&2; exit 2 ;;
esac
```

Salve com finais de linha LF. No terminal da **máquina**, dê permissão de execução ao arquivo uma vez. O `./` pede ao terminal que procure `m` nesta pasta. Se o sistema de arquivos impedir a execução direta, use `sh m help` e troque `./m` por `sh m` nos exemplos.

```bash
# Máquina
chmod +x m
./m help
./m dotnet --version
./m build
./m cli
```

A ajuda funciona mesmo com a bancada parada. Para trabalhar, `./m up` inicia os serviços, `./m shell` abre uma sessão de Bash em `dev` e `./m down` encerra a bancada preservando os volumes. Depois de abrir o Bash, volte a digitar `dotnet` diretamente. O Docker é controlado pela máquina.

### Siga uma chamada pelo arquivo

Acompanhe `./m dotnet build Circula.slnx --no-restore` com o dedo.

1. `#!/bin/sh` escolhe o interpretador da máquina. `set -eu` interrompe o script em caso de falha de um comando simples ou uso de variável não definida. `dirname "$0"` localiza a pasta do script. O `cd` entra nela, ignorando o caminho de busca `CDPATH`. Assim o Compose encontra o projeto certo.
2. `${1:-help}` lê a primeira palavra ou escolhe a ajuda. `shift` retira `dotnet` da lista. O `case` seleciona o ramo `dotnet)`, que chama a função `dev` com `dotnet` e os argumentos restantes.
3. `"$@"` preserva cada argumento, inclusive um nome de arquivo com espaços. A função verifica se a entrada e a saída estão ligadas ao terminal. Se uma delas for redirecionada, `-T` desativa o terminal virtual do Compose. O resultado ainda pode ser enviado para outro programa.
4. O SDK recebe `dotnet build Circula.slnx --no-restore`. O código de saída volta à máquina. Um comando desconhecido ou uma opção inesperada em `down` produz uma mensagem na saída de erro (`>&2`) e código 2. A função `sem_argumentos` evita, por exemplo, apagar volumes por engano com uma opção adicional.

### O que fazer quando falta um atalho?

Imagine que você encontrou `dotnet new console --help` na documentação e quer descobrir as opções do modelo sem criar outro projeto. Escolha **uma** das três formas.

| Onde você está | O que digitar |
| --- | --- |
| Dentro de `dev` | `dotnet new console --help` |
| Na máquina, por extenso | `docker compose exec dev dotnet new console --help` |
| Na máquina, com o script | `./m dotnet new console --help` |

Use `./m dotnet` para experimentar subcomandos, opções e caminhos por conta própria. O SDK enxerga os arquivos de `/work`. Para manter uma variável entre vários comandos ou trabalhar em outra pasta, prefira uma sessão de `./m shell`.

Ao longo do livro, vamos executar cada operação nova por extenso, entender por que ela existe e só então encurtar a parte repetitiva. Quando aparecer **Acrescente em `m`**, insira o trecho antes de `help|-h|--help)`. Em **Ajuda de `m`**, acrescente a linha logo acima do `HELP` que fecha a ajuda. Confira com `./m help`. No projeto pronto, o arquivo já contém todos os acréscimos. Ao criar um projeto ou uma migration, escolha uma forma de executar a tarefa para não tentar criá-la duas vezes.

No [próximo capítulo](02%20-%20Valores%20e%20decisoes.md) vamos entender os tipos que representam as quantidades de exemplares.
