# Antes de ligar a placa

Um letreiro responde no seu próprio endereço. Isso demonstra que o passageiro consegue vê-lo pelo endereço da estação? Vamos separar o programa que escreve a mensagem, o nó que o recebe e o cliente que confere o percurso.

**Use apenas uma máquina de estudo descartável.** O nó exige modo privilegiado. Leia os limites e confira o contexto no [capítulo 1](01%20-%20Uma%20placa%20para%20v%C3%A1rios%20ve%C3%ADculos.md) antes de prosseguir. A montagem dos arquivos e a conferência estática abaixo dispensam subir o nó. Pare nessa conferência se a máquina não for apropriada.

## O primeiro diretório

Use Bash, um editor e Docker com Compose para contêineres Linux. No Windows, use o Bash do WSL integrado ao Docker. A primeira construção precisa de internet. Parta de uma pasta nova, sem arquivos de outra edição. Se `mkdir` avisar que o nome já existe, escolha outro. Entre na pasta que acabou de criar.

```bash
mkdir frota && cd frota
docker context show
docker version
docker compose version
```

Verifique se o contexto mostrado pertence à máquina descartável de estudo. Em caso de dúvida, pare antes de construir ou subir o nó.

Cada título **Arquivo** ou **Executável** dá o caminho a partir dessa pasta. Crie as subpastas no editor e salve apenas o bloco seguinte, sem as cercas de Markdown, em UTF-8 sem BOM, com fins de linha Unix (LF). Preserve pontos iniciais e maiúsculas. Termine a última linha com LF, salvo onde estiver indicado “sem quebra final”. Se o editor acrescentar uma quebra ao JSON, os bytes mudam, embora o conteúdo lido seja o mesmo. Os demais blocos desta montagem são comandos para o terminal.

## Peças que as aulas já ensinam a escrever

Crie as pastas `aulas` e `k8s`. Primeiro use a tabela para buscar os blocos completos nas páginas indicadas. A composição entra já na primeira construção, embora só abra o capítulo 2. O bloco `shell` das duas últimas linhas é o roteiro auxiliar inteiro. Reserve o bloco `sh` de cada capítulo para a tarefa numerada.

| Onde buscar | Bloco | Salvar como |
| --- | --- | --- |
| [capítulo 1](01%20-%20Uma%20placa%20para%20v%C3%A1rios%20ve%C3%ADculos.md) | `csharp` | `Program.cs` |
| [capítulo 2](02%20-%20Um%20n%C3%B3%20dentro%20da%20bancada.md) | `yaml` | `compose.yaml` |
| [capítulo 3](03%20-%20O%20primeiro%20ve%C3%ADculo%20em%20servi%C3%A7o.md) | `yaml` | `k8s/isolado.yaml` |
| [capítulo 4](04%20-%20Quem%20mant%C3%A9m%20a%20frota%20em%20movimento.md) | `yaml` | `k8s/linha.yaml` |
| [capítulo 5](05%20-%20Um%20endere%C3%A7o%20para%20todas%20as%20r%C3%A9plicas.md) | `yaml` | `k8s/placa.yaml` |
| [capítulo 7](07%20-%20Uma%20linha%20nova%20sem%20recompilar.md) | `yaml` | `k8s/config.yaml` |
| [capítulo 12](12%20-%20Uma%20r%C3%A9plica%20desaparece%20durante%20a%20viagem.md) | `shell` | `trafego` |
| [capítulo 13](13%20-%20A%20vers%C3%A3o%20que%20n%C3%A3o%20consegue%20entrar.md) | `shell` | `entrega` |

Em cada um dos 14 capítulos copie o único bloco `sh` em `aulas/NN`, com dois algarismos e sem extensão, de `aulas/01` até `aulas/14`. Para executar a conferência estática do fim da montagem, complete primeiro todos os arquivos. Se quiser montar os exercícios aos poucos, adie essa conferência até ter os 14. No primeiro caso, volte às aulas para estudar cada um dos blocos que transcreveu. Preserve os espaços iniciais dos manifestos YAML. A estrutura depende deles.

## O que entra na compilação

O projeto diz o que pedimos ao NuGet. A trava registra as versões resolvidas, inclusive as que vieram por outras bibliotecas. O modo bloqueado faz a montagem parar se o pedido e a trava discordarem. Assim uma mudança de biblioteca não se confunde com a mudança do exercício.

### Arquivo `Frota.csproj`

```xml
<Project Sdk="Microsoft.NET.Sdk.Web">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <Nullable>enable</Nullable>
    <RestorePackagesWithLockFile>true</RestorePackagesWithLockFile>
    <TreatWarningsAsErrors>true</TreatWarningsAsErrors>
    <ImplicitUsings>enable</ImplicitUsings>
    <StaticWebAssetsEnabled>false</StaticWebAssetsEnabled>
  </PropertyGroup>
  <ItemGroup>

  </ItemGroup>
</Project>
```

### Arquivo `packages.lock.json` · sem quebra final

```json
{
  "version": 1,
  "dependencies": {
    "net10.0": {}
  }
}
```

## O que cabe no nó

A etapa de publicação usa a classe do primeiro capítulo. Siga o caminho de `/app` até o arquivo de imagem criado por `empacotar`. O nó precisa enxergar a imagem que vai iniciar. Uma imagem que existe no Docker de fora não aparece por esse motivo no armazenamento de dentro.

### Arquivo `empacotar`

```bash
#!/usr/bin/env bash
set -euo pipefail
# Um arquivo Docker por imagem Linux. Só uma camada, sem segredos ou cliente externo.
dir=$1 nome=$2 comando=$3 uid=$4
destino=$(mktemp -d)
tar --numeric-owner --sort=name -C "$dir" -cf "$destino/layer.tar" .
cd "$destino"
soma=$(sha256sum layer.tar | cut -d' ' -f1)
cat >config.json <<EOF
{"architecture":"$TARGETARCH","os":"linux","config":{"User":"$uid","Entrypoint":$comando,"Env":["PATH=/usr/bin:/bin","HOME=/tmp","DOTNET_PROCESSOR_COUNT=1"]},"rootfs":{"type":"layers","diff_ids":["sha256:$soma"]}}
EOF
id=$(sha256sum config.json | cut -d' ' -f1)
mv config.json "$id.json"
echo "[{\"Config\":\"$id.json\",\"RepoTags\":[\"docker.io/$nome\"],\"Layers\":[\"layer.tar\"]}]" > manifest.json
tar -cf "/imagens/${nome##*/}.tar" "$id.json" manifest.json layer.tar
```

### Arquivo `.dockerignore`

```text
**
!Frota.csproj
!packages.lock.json
!Program.cs
!empacotar
```

### Arquivo `Dockerfile`

```dockerfile
FROM mcr.microsoft.com/dotnet/sdk:10.0.405 AS fonte
WORKDIR /src
COPY Frota.csproj packages.lock.json Program.cs ./
RUN dotnet restore --locked-mode && dotnet publish --no-restore -c Release -o /app /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0.16 AS produto
COPY --from=fonte /app /app
FROM rancher/mirrored-pause:3.6@sha256:74c4244427b7312c5b901fe0f67cbc53683d06f4f24c6faee65d4182bf0fa893 AS pausa
FROM rancher/k3s:v1.36.7-k3s1@sha256:554a006738a9a290295ac4bcd3c14ec850e75da3bec7b112da4131d5f9ab202f AS k3s

FROM fonte AS imagens
ARG TARGETARCH
COPY --from=produto / /raiz/
COPY --from=pausa /pause /minimo/pause
COPY empacotar ./
RUN mkdir -p /imagens && \
    bash empacotar /raiz estudo/frota:1 '["/usr/bin/dotnet","/app/Frota.dll"]' 1654 && \
    bash empacotar /minimo rancher/mirrored-pause:3.6 '["/pause"]' 65535

FROM k3s AS estacao
COPY --from=imagens /imagens/ /var/lib/rancher/k3s/agent/images/

FROM fonte AS dev
COPY --from=k3s /bin/k3s /usr/local/bin/kubectl
ENV HOME=/home/app DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
USER app
WORKDIR /livro
```

## Quem dá a partida

Antes de ler uma tarefa, `ensaio` verifica o endereço do cliente e o nome do nó. Observe a chamada `source`. É assim que o roteiro recebe as funções de espera e de registro. Rodar `bash aulas/01` isoladamente perderia essas funções.

### Arquivo `ensaio`

```bash
#!/usr/bin/env bash
set -euo pipefail
n=${1:?aula}
modo=${2:-aula}
[[ $n =~ ^(0[1-9]|1[0-4])$ && ( $modo == erro || $modo == aula ) ]] || exit 2
export KUBECONFIG=/cliente/entrada
servidor=$(kubectl config view --minify -o 'jsonpath={.clusters[0].cluster.server}')
[[ $servidor == https://no:6443 ]]
no=$(kubectl --request-timeout=10s get nodes -o name)
[[ $no == node/estacao ]]
k(){
  if [[ $1 == get ]]; then
    kubectl --request-timeout=10s -n default "$@"
  else
    kubectl -n default "$@"
  fi
}
esperar(){
  local fim=$((SECONDS+150))
  until "$@"; do
    if (( SECONDS >= fim )); then echo "Prazo excedido em $1" >&2; return 1; fi
    sleep 1
  done
}
falha=""
registrar(){
  [[ -z $falha ]]
  falha=$1
  echo "DEFEITO $n $falha"
}
placa(){ curl -fsS --max-time 3 http://no:30080/placa; }
destinos(){
  k get endpointslice -l kubernetes.io/service-name=placa \
    -o 'jsonpath={range .items[*].endpoints[*]}{.targetRef.name}={.conditions.ready}{"\n"}{end}' |
    awk -F= '$2=="true" {if ($1 !~ /^linha-[a-z0-9-]+$/ || vistos[$1]++) exit 1; print $1}' | sort
}
contar(){
  local total
  total=$(destinos | wc -l) || return 1
  [[ $total == "$1" ]]
}
pertence(){
  local pod
  while IFS= read -r pod; do
    if [[ -n $pod && $1 == "$2 v1 $pod" ]]; then return 0; fi
  done <<< "$3"
  return 1
}
responde(){
  local texto lista
  texto=$(placa 2>/dev/null) || return 1
  lista=$(destinos) || return 1
  pertence "$texto" "$1" "$lista"
}
conferir_placas(){
  local lista pod texto
  lista=$(destinos) || return 1
  [[ -n $lista && $(wc -l <<< "$lista") == "$1" ]] || return 1
  while IFS= read -r pod; do
    texto=$(kubectl --request-timeout=10s get --raw \
      "/api/v1/namespaces/default/pods/$pod:8080/proxy/placa") || return 1
    [[ $texto == "$2 v1 $pod" ]] || return 1
  done <<< "$lista"
}
estavel(){
  k rollout status deployment/linha --timeout=150s
  esperar contar "$1"
  esperar responde "${2:-Praia}"
  esperar conferir_placas "$1" "${2:-Praia}"
}
base(){
  k apply -f k8s/config.yaml -f k8s/linha.yaml -f k8s/placa.yaml
  k scale deployment/linha --replicas=2
  estavel 2
}
reinicios(){
  local total
  total=$(k get pod "$1" -o 'jsonpath={.status.containerStatuses[0].restartCount}') || return 1
  [[ $total =~ ^[0-9]+$ ]] || return 1
  echo "$total"
}
source "aulas/$n"
[[ -n $falha ]]
if [[ $modo == erro ]]; then echo "FALHA $n $falha" >&2; exit 42; fi
echo "RECUPERADA $n"
```

### Arquivo `validar`

```bash
#!/usr/bin/env bash
set -euo pipefail
if (( $# == 0 )); then set -- {01..14}; fi
for n; do
  echo "ETAPA $n"
  bash ensaio "$n" aula
done
```

### Executável `m`

```bash
#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")"
acao=${1:-help}
if [[ $acao != help ]]; then
  : "${COMPOSE_PROJECT_NAME:?exporte o nome da sua bancada}"
fi
if (($#)); then shift; fi
dev(){ docker compose run --rm -T dev "$@"; }
case "$acao" in
  up) docker compose build no dev && docker compose up -d --wait no ;;
  down) docker compose down --volumes ;;
  k) dev kubectl "$@" ;;
  dotnet) dev dotnet "$@" ;;
  shell) docker compose run --rm dev bash "$@" ;;
  aula|erro) dev bash ensaio "${1:?use dois dígitos}" "$acao" ;;
  validar) dev bash validar "$@" ;;
  *) echo './m up | aula NN | erro NN | k ... | dotnet ... | shell | validar | down' ;;
esac
```

### Arquivo `LICENSE-CODE.txt`

```text
Tucanuvem · Código próprio dos projetos e exemplos dos livros

Este aviso abrange o código original da coleção, inclusive os exemplos nos capítulos.
Os textos, capas, ilustrações e materiais de terceiros têm condições próprias.
Consulte https://tucanuvem.up.railway.app/termos e os avisos específicos de cada projeto.

MIT License

Copyright (c) 2026 Amsterdan Vasconcelos (Tucanuvem)

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
```

## Quem pode executar o quê

Salvar texto não dá permissão de execução. Marque só os arquivos indicados como executáveis. O prefixo `./` escolhe o programa desta pasta. Antes de rodar, leia o que ele encaminha ao Docker.

```bash
chmod +x m
```

## A conferência que não sobe o nó

Inspecione a composição e peça ao Bash do SDK que leia a sintaxe de cada roteiro. Passe um arquivo por chamada. Os demais argumentos de `bash -n arquivo outro` seriam apenas parâmetros do primeiro.

```bash
docker compose config --quiet
docker run --rm --network none -v "$PWD:/livro:ro" -w /livro \
  mcr.microsoft.com/dotnet/sdk:10.0.405 \
  bash -ec 'for f in empacotar ensaio validar m trafego entrega aulas/{01..14}; do bash -n "$f"; done'
```

A leitura sem erro não diz se há uma réplica pronta. Volte ao [capítulo 1](01%20-%20Uma%20placa%20para%20v%C3%A1rios%20ve%C3%ADculos.md) no `export`. No ambiente descartável, observe o 404 da rota errada antes de aceitar `RECUPERADA 01`. Confira `docker context show` por conta própria em cada terminal antes de iniciar. O atalho exige o nome do projeto. O ensaio confere o endereço interno do Kubernetes e o nome do nó. Nenhuma dessas verificações seleciona a máquina Docker para você. Mantenha as proteções. Depois de completar as 14 aulas, escolha um dos dois comandos equivalentes para a validação inteira.

```bash
docker compose run --rm -T dev bash validar
./m validar
```

[Sumário](Sum%C3%A1rio.md) · [Voltar à primeira aula](01%20-%20Uma%20placa%20para%20v%C3%A1rios%20ve%C3%ADculos.md)
