# 1. Uma placa para vários veículos

Lia chegou ao terminal com duas malas. A placa diz “Praia”. Ela só precisa confiar que a informação continuará ali enquanto atravessa a plataforma. Do lado de dentro da cabine, uma pessoa acaba de pedir para trocar o computador que alimenta a placa.

Podemos fazer essa troca sem apagar a informação? Vamos trabalhar primeiro com uma única cópia do programa. Depois veremos quem pode manter outras cópias de pé, como o pedido chega até uma delas e como provar o que os passageiros viram durante uma falha.

## Comece numa máquina de estudo

Use uma máquina descartável com Docker para contêineres Linux, Compose v2, Bash e editor. Validamos em Linux x86-64, com cgroups v2. Reserve pelo menos duas CPUs para o Docker. O nó limita seu consumo a duas. Disponha de memória para o nó de até 2.400 MiB, o cliente, o processo de construção e o próprio Docker. A primeira montagem precisa de internet e espaço para várias imagens.

**Leia antes de subir.** O projeto executa uma distribuição de Kubernetes chamada [K3s](https://docs.k3s.io/advanced) dentro de um contêiner em [modo privilegiado](https://docs.docker.com/reference/cli/docker/container/run/). Essa permissão amplia o acesso do nó ao kernel e aos dispositivos do computador. Use um ambiente exclusivo que possa descartar. Não use um computador compartilhado, servidor de produção ou máquina com informações sensíveis. Pare aqui se o seu ambiente não permite esse privilégio. Não desative proteções para contornar a restrição.

Quer escrever também a infraestrutura? Siga a [montagem a partir de uma pasta vazia](Montagem%20A%20-%20Antes%20de%20ligar%20a%20placa.md). Ao voltar, mantenha a pasta que criou e comece no bloco do `export`. O download e a extração a seguir são a alternativa pronta.

Guarde o [pacote do Frota](arquivos/frota.tar.gz) em uma pasta vazia. Confira o contexto do Docker antes de usar a sua máquina de estudo local.

```bash
docker context show
docker version
docker compose version
docker run --rm --network none --user "$(id -u):$(id -g)" \
  -v "$PWD:/estudo" -w /estudo mcr.microsoft.com/dotnet/sdk:10.0.405 \
  tar xzf frota.tar.gz
```

Com a pasta pronta por qualquer dos dois caminhos, dê um nome à instalação.

```bash
export COMPOSE_PROJECT_NAME="frota-$(cat /proc/sys/kernel/random/uuid)"
echo "$COMPOSE_PROJECT_NAME"
```

A imagem é obtida antes da extração. Somente a pasta de trabalho fica montada nesse contêiner de extração. O processo recebe seus identificadores de usuário e grupo para que você possa editar os arquivos. Se baixou o pacote, faça uma segunda extração em outra pasta para consulta. Anote o nome que apareceu. O comando acima gera um nome novo para a primeira instalação. Para retomar, volte à pasta e use `export COMPOSE_PROJECT_NAME=nome-anotado`, substituindo o exemplo pelo nome que guardou. Em toda janela, confirme primeiro o contexto local descartável com `docker context show`. Depois confira a bancada com `echo "$COMPOSE_PROJECT_NAME"` e `docker compose ps -a` antes de continuar. O atalho `./m` recusa operações sem o nome. Se encerrou com `down --volumes`, o estado anterior foi descartado e é preciso subir uma bancada nova.

Preserve uma cópia dos arquivos que você montou ou extraiu. Mesmo antes de estudar `compose.yaml` na segunda aula, precisamos dele para o primeiro ensaio. O executor `ensaio` e os manifestos em `k8s` também vêm prontos. A cada aula, refaça o arquivo indicado dentro dessa estrutura. A aula 6 abre as funções de verificação que já usamos e a aula 7 explica a origem do valor `Praia`.

## Defina o que a placa conta

Escreva em `Program.cs` uma resposta com três partes. A primeira é o destino. A segunda identifica a edição em uso. A terceira mostra qual computador respondeu. Vamos usá-la na bancada para seguir as trocas. Reveja a exposição dessa informação antes de desenhar uma API externa.

```csharp
var builder = WebApplication.CreateSlimBuilder(args);
builder.Logging.ClearProviders();
var app = builder.Build();
var linha = Environment.GetEnvironmentVariable("LINHA") ?? "Praia";
var versao = Environment.GetEnvironmentVariable("EDICAO") ?? "v1";
var nome = Environment.MachineName;
app.MapGet("/placa", () => $"{linha} {versao} {nome}");
app.MapGet("/vivo", () => File.Exists("/tmp/travado")
    ? Results.StatusCode(503) : Results.Ok());
app.MapGet("/pronto", () => versao == "ruim" || File.Exists("/tmp/espera")
    ? Results.StatusCode(503) : Results.Ok());
app.Urls.Add("http://0.0.0.0:8080");
app.Lifetime.ApplicationStopping.Register(() => Console.WriteLine($"encerrando {nome}"));
Console.WriteLine($"início {nome} {linha} {versao}");
await app.RunAsync();
```

Os dois caminhos auxiliares devolvem sucesso ou falha para quem supervisiona o programa. Deixe os arquivos de marcação ausentes por enquanto. A aplicação escuta a porta 8080 em todas as interfaces do próprio contêiner.

## Prepare e observe

Se partiu de uma pasta vazia, salve o bloco `sh` abaixo em `aulas/01` antes de executar os comandos. Escolha as chamadas completas ou os atalhos. Rode uma linha de cada vez. Pare ao primeiro erro inesperado. A chamada com `erro` repete a experiência e devolve 42 depois de comprovar o defeito e recuperar. Para conferir, rode `echo "$?"` imediatamente após essa chamada. Uma falha de conexão ou compilação não conta. `validar 01` repete a aula e deve terminar com zero.

Abra `Dockerfile` e `compose.yaml` antes de seguir. A montagem compila o código e reserva a imagem de execução. O nó é o único serviço privilegiado. Ele não publica portas nem recebe o socket do Docker ou pastas do computador. A credencial administrativa é criada para o laboratório e compartilhada com o cliente por volume próprio. Não a copie nem a mostre em logs. A rede de execução é interna. O capítulo seguinte explica a montagem por dentro.

```bash
docker compose build no dev
docker compose up -d --wait no
docker compose ps
docker compose run --rm -T dev dotnet --version
docker compose run --rm -T dev bash ensaio 01 aula
docker compose run --rm -T dev bash ensaio 01 erro
docker compose run --rm -T dev bash validar 01
```

A primeira aula usa o cliente para executar a API diretamente, sem depender da distribuição do tráfego pelos pods. Refaça `aulas/01`. Aguarde uma resposta real, consulte de propósito uma rota inexistente e recupere a placa. `trap` encerra apenas o processo iniciado pelo exercício.

```sh
dotnet /app/Frota.dll &
pid=$!
trap 'kill "$pid" 2>/dev/null || true' EXIT
local_ok(){ curl -fsS --max-time 2 http://127.0.0.1:8080/pronto >/dev/null 2>&1; }
esperar local_ok
codigo=$(curl -sS -o /dev/null -w '%{http_code}' http://127.0.0.1:8080/partidas)
[[ $codigo == 404 ]]
registrar "rota errada devolveu $codigo"
texto=$(curl -fsS http://127.0.0.1:8080/placa)
echo "$texto"
[[ $texto == "Praia v1 "* ]]
```

Procure o 404 de `/partidas` e a resposta `Praia v1` com o nome da máquina em `/placa`. Os arquivos numerados são trechos Bash executados por `ensaio` dentro do cliente. O roteiro confere o endereço interno e o nome do único nó antes de qualquer exercício. `registrar` exige uma falha demonstrada pelo código anterior. Cada aula testa a recuperação. O modo `erro` repete o cenário e termina com código 42 depois da limpeza para você praticar o tratamento da falha. Se o defeito esperado não ocorrer ou a recuperação falhar, a prova é interrompida.

## Dê nomes curtos aos comandos que entendeu

Crie o arquivo `m` comparando com o incluído no pacote. O atalho separa a ação dos demais argumentos, preservados por `"$@"`. Os comandos de operação do cluster ficarão claros quando precisarmos deles.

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

```bash
chmod +x m
./m up
./m aula 01
./m erro 01
./m validar 01
docker compose run --rm -T dev dotnet --list-sdks
./m dotnet --list-sdks
docker compose run --rm dev bash
```

Experimente `dotnet --info`, `ls /app` e `exit`. Volte com `./m shell`. Faça alterações na pasta do editor. Para substituir o código incorporado à imagem, encerre a bancada e reconstrua. Para mudar apenas um roteiro, basta salvá-lo e executá-lo de novo.

Ao parar, `docker compose down --volumes` ou `./m down` remove também o acesso temporário e o estado do cluster desse projeto. Use essa opção apenas na bancada descartável. Nenhuma edição do seu código depende desses volumes.

---

[Sumário](Sum%C3%A1rio.md) · [Um nó dentro da bancada](02%20-%20Um%20n%C3%B3%20dentro%20da%20bancada.md)
