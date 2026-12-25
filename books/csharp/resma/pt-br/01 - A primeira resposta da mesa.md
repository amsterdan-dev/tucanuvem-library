# 1. A primeira resposta da mesa

Clara lê “Mesa aberta · 01”. Davi diz que já mudou para 02. Os dois têm razão? Vamos criar uma situação em que os dois conseguem provar o que viram.

## O que vai morar onde

Desenhe um retângulo para a sua máquina, outro dentro para o contêiner e uma pasta tocando os dois. O editor grava na pasta. O SDK dentro do retângulo menor lê o arquivo, compila e inicia um processo. O navegador vê só uma resposta HTTP.

**Máquina A**, a partir de um diretório onde você pode criar uma pasta nova.

```bash
docker version
docker compose version
mkdir "Mesa Resma"
cd "Mesa Resma"
mkdir -p dev .perfil .entrega
chmod 700 .entrega
printf 'resma-estudo-%s-%s\n' "$RANDOM" "$RANDOM" > .nome
export COMPOSE_PROJECT_NAME="$(cat .nome)" DONO="$(id -u):$(id -g)"
```

Confira Client e Server. Se aparecer apenas Client, verifique se o mecanismo de contêineres Linux está em execução. Use Compose v2 recente ou posterior. Guarde um nome diferente por cópia. Na **Máquina B** entre na mesma pasta e repita só o `export`. Ele vale até fechar o terminal. Em cada terminal reaberto repita o `export` antes de usar `docker compose` diretamente. O futuro `./m` define as variáveis apenas para os processos que ele inicia. A pasta `.entrega` fica vazia até o capítulo 37. Vamos cobri-la com um diretório temporário dentro dos contêineres de estudo para que nem o SDK veja os arquivos privados da implantação.

**Arquivo `.gitignore`**

```text
.nome
.perfil/
**/bin/
**/obj/
.entrega/
*.dump
.env
```

**Arquivo `dev/Dockerfile`**

```text
FROM mcr.microsoft.com/dotnet/sdk:10.0.405
ENV HOME=/perfil DOTNET_CLI_HOME=/perfil DOTNET_NOLOGO=1 \
    DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_GENERATE_ASPNET_CERTIFICATE=false
WORKDIR /work
```

`FROM` escolhe o compilador. `ENV` indica onde a ferramenta guarda configuração e pacotes. `WORKDIR` torna `src` relativo a `/work`. O segundo caminho em cada montagem é o que o processo enxerga. Escrever com seu identificador evita criar arquivos de administrador no Linux.

**Arquivo `compose.yaml`**

```yaml
services:
  dev: &sdk
    build: ./dev
    user: "${DONO:?defina DONO}"
    volumes: [".:/work", "./.perfil:/perfil"]
    tmpfs: ["/work/.entrega:mode=0700"]
    ports: ["127.0.0.1:5080:8080"]
    command: dotnet run --project src/Resma.Web --urls http://0.0.0.0:8080
```

```bash
docker compose build dev
docker compose run --rm -T dev dotnet --info
docker compose run --rm -T dev dotnet new sln -n Resma
docker compose run --rm -T dev dotnet new web --no-https --no-restore -o src/Resma.Web
docker compose run --rm dev bash
```

**Dentro de dev**, rode `pwd`, `id` e `ls -ln`. Confira `/work` e o dono de `Resma.slnx`. Saia com `exit`. Os contêineres avulsos de `run --rm` desapareceram. Confira pelo editor que os arquivos ficaram. `-T` desliga o terminal interativo. Se houver recusa de escrita, verifique o dono de `.perfil` e o valor de `DONO`.

## Um caminho curto para o mesmo comando

**Arquivo `m`**

```bash
#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")"
mkdir -p .perfil .entrega
chmod 700 .entrega
if [[ ! -s .nome ]]; then
  printf 'resma-estudo-%s-%s\n' "$RANDOM" "$RANDOM" > .nome
fi
export COMPOSE_PROJECT_NAME="$(cat .nome)" DONO="$(id -u):$(id -g)"
dc() { docker compose "$@"; }
dev() { dc run --rm -T dev "$@"; }
acao=${1:-help}
if (($#)); then shift; fi
case "$acao" in
  preparar) dc build dev ;;
  dotnet) dev dotnet "$@" ;;
  shell) dc run --rm dev bash ;;
  parar) dc --profile '*' down ;;
  help) grep -E '^  [a-z-]+\)' "$0" | cut -d ')' -f1 ;;
  *) echo "Use ./m help" >&2; exit 2 ;;
esac
```

`shift` tira o nome da ação. `"$@"` mantém cada argumento inteiro, inclusive um caminho com espaços. A solução é uma lista de projetos. Exclua pelo editor apenas os arquivos recém-gerados `src/Resma.Web/Properties/launchSettings.json`, `appsettings.json` e `appsettings.Development.json` desse projeto. Na pasta do projeto web, substitua `Resma.Web.csproj` e `Program.cs`. Na raiz da solução, crie também `Directory.Build.props`. São três blocos. Os caminhos contam a partir da pasta onde está `m`.

**Arquivo `src/Resma.Web/Resma.Web.csproj`**

```xml
<Project Sdk="Microsoft.NET.Sdk.Web">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>
</Project>
```

**Arquivo `Directory.Build.props`**

```xml
<Project>
  <PropertyGroup>
    <RestorePackagesWithLockFile>true</RestorePackagesWithLockFile>
  </PropertyGroup>
</Project>
```

**Arquivo `src/Resma.Web/Program.cs`**

```csharp
var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();
app.MapGet("/turno", () => "Mesa aberta · 01");
app.Run();
public partial class Program { }
```

O construtor reúne a configuração. `Build` cria a aplicação. `MapGet` associa método e caminho à função que devolve a frase. `Run` mantém o servidor ouvindo. Tornamos `Program` acessível aos testes futuros. O arquivo de propriedades pede ao NuGet para registrar as versões resolvidas em cada `packages.lock.json`. Guarde esses arquivos.

```bash
chmod +x m
./m dotnet --info
./m dotnet sln Resma.slnx add src/Resma.Web
docker compose up dev
```

**Máquina B**, espere o anúncio de escuta e rode `docker compose exec -T dev curl -fsS http://127.0.0.1:8080/turno`. Aqui `exec` entra no serviço já iniciado. O navegador da máquina usa [a porta publicada](http://127.0.0.1:5080/turno). Se 5080 estiver ocupada, mude só o número do meio no mapeamento e nos endereços do navegador.

## Davi salvou e Clara não viu

Mude 01 para 02 no arquivo e consulte de novo. Antes de reiniciar, rode `docker compose exec -T dev cat src/Resma.Web/Program.cs`. Arquivo 02 com resposta 01 indica que o processo usa a compilação anterior. Arquivo 01 sugere outra pasta ou uma alteração ainda não salva. Pare A com Ctrl+C, repita `docker compose up dev` e obtenha 02. Restaure 01, reinicie, confirme e pare. Use `./m parar` para remover os contêineres conservando a pasta.

**Faça sem o roteiro.** Descubra se o atalho distingue ação desconhecida de caminho inválido. Tente `./m desconhecida` e, imediatamente, `echo $?`. Depois tente `./m dotnet sln Resma.slnx add "pasta ausente/Web"`.

**Conferência.** O primeiro devolve 2 antes de criar um contêiner. O segundo chega ao SDK com um só caminho ausente. Confira `./m dotnet sln Resma.slnx list`. Deve haver apenas a aplicação. Agora temos como provar qual programa está na mesa. Falta decidir o que ele deve cobrar.

[Sumário](Sum%C3%A1rio.md) · [Quando dois significam vinte](02%20-%20Quando%20dois%20significam%20vinte.md)
