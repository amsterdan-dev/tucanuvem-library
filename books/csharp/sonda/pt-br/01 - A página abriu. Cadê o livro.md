# 1. A página abriu. Cadê o livro?

Às 8h, o painel da equipe diz que a feira está no ar. Às 8h02, Lia aponta a câmera para o cartaz da entrada, vê o título da feira e uma mensagem de erro no lugar do livro. A atendente abre o endereço no próprio celular. Assim que vê o nome da feira, conclui que o problema é o aparelho de Lia.

Anote sua aposta. Se o servidor responder **200 OK** ao endereço do cartaz, qual dessas duas pessoas terá razão? Guarde a resposta até ver as duas linhas que o navegador vai produzir.

![O cartaz leva à página da feira. O navegador lê a página e pede a ficha. Só depois o título pode aparecer.](imagens/cartaz.png)

## Antes de digitar código, risque o endereço no papel

```text
http://feira:8080/livros/43?origem=cartaz#ficha
       └────────┘└────────┘└────────────┘└────┘
       autoridade caminho     consulta   fragmento
```

Uma URL indica como localizar um recurso. Leia da esquerda para a direita.

- O **esquema** `http` escolhe como nos comunicaremos. O tráfego aqui passa em claro numa rede de ensaio. Use apenas dados fictícios.
- A **autoridade** traz o nome do servidor, `feira`, e a porta, `8080`. Mais de um serviço pode atender na mesma máquina. Se omitíssemos a porta nesse endereço HTTP, o cliente usaria 80.
- O **caminho** `/livros/43` identifica o documento. A **consulta** começa em `?`. Decidimos que `origem=cartaz` indica de onde veio a visita. HTTP não atribui esse significado ao parâmetro.
- O **fragmento** começa em `#`. O navegador pode usá-lo para localizar o elemento cujo identificador é `ficha`. Você vai procurar o fragmento no servidor e comparar o que encontrou com a [seção 3.5 da RFC 3986](https://www.rfc-editor.org/rfc/rfc3986.html#section-3.5).

Ao pedir um **documento**, o cliente envia uma requisição e recebe uma resposta com um código de estado, metadados chamados cabeçalhos e, aqui, um corpo de texto HTML. O navegador interpreta esse texto e pode encontrar instruções para fazer novos pedidos. Nosso servidor também entrega um segundo recurso, uma ficha em JSON, um formato de dados. O programa da página decide quando pedi-la.

```text
Lia → navegador → GET /livros/43?origem=cartaz → servidor
                ← HTML com título e programa  ←
       programa → GET /api/livros/43           → servidor
                ← dados ou erro               ←
       programa → atualiza o parágrafo na tela
```

Um mesmo processo vai atender as duas rotas. Isso deixa uma pergunta bem delimitada. Pode haver duas respostas diferentes sem nenhum servidor cair?

## Monte uma bancada que você possa descartar

Na **Máquina A**, abra um terminal Bash comum, fora de uma sessão de administrador. Use Docker para contêineres Linux com o plugin Compose. O primeiro comando verifica se o cliente conversa com o motor. O segundo confere o orquestrador que lerá nossa descrição dos serviços. Crie uma pasta vazia e entre nela. Mantenha os demais terminais da máquina nessa pasta.

```bash
# Máquina A
docker version
docker compose version
mkdir sonda
cd sonda
```

Se a resposta trouxer apenas o cliente, inicie o motor e confira o acesso da sua conta. A primeira montagem baixa imagens grandes e pacotes. Reserve alguns gigabytes. Crie os arquivos a seguir pelo editor, incluindo as subpastas. Salve com UTF-8 e finais de linha LF.

**Arquivo `dev/Dockerfile`**

```dockerfile
FROM mcr.microsoft.com/dotnet/sdk:10.0.405 AS sdk
FROM mcr.microsoft.com/playwright:v1.66.0-noble
COPY --from=sdk /usr/share/dotnet /usr/share/dotnet
ENV PATH="/usr/share/dotnet:${PATH}" DOTNET_ROOT=/usr/share/dotnet \
    DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1 \
    NODE_PATH=/opt/sonda/node_modules HOME=/tmp
RUN npm install --prefix /opt/sonda --no-audit --no-fund playwright@1.66.0 \
 && apt-get update \
 && apt-get install -y --no-install-recommends iproute2 bind9-dnsutils bind9 python3 \
 && rm -rf /var/lib/apt/lists/*
WORKDIR /work
USER 1000:1000
```

Uma imagem reúne os arquivos de um ambiente. Um contêiner é uma instância dessa imagem em execução. A primeira linha dá o apelido `sdk` à origem do compilador. A segunda fornece o Linux, o Node e os navegadores. Copiamos a distribuição do .NET e indicamos onde achar `dotnet`. Assim a API, o cliente e os testes partem da mesma bancada. O custo é o tamanho, aceitável aqui, caro para distribuir uma API.

O [Playwright](https://playwright.dev/docs/docker) permite comandar o Chromium por código. A versão do pacote precisa corresponder aos navegadores da imagem. Instalamos o pacote em `/opt/sonda` e indicamos o diretório em `NODE_PATH`. O `apt-get` acrescenta ferramentas para inspecionar interfaces e resolver nomes nas próximas aulas. Python serve à reconstrução editorial. A instalação acontece durante o build. O trabalho diário começa como usuário comum em `/work`, com um diretório pessoal temporário. Use o navegador automatizado apenas para nossas páginas locais.

**Arquivo `compose.yaml`**

```yaml
name: sonda
x-bancada: &bancada
  build: ./dev
  init: true
  user: "${DEV_UID:-1000}:${DEV_GID:-1000}"
  volumes:
    - .:/work
  environment:
    NUGET_PACKAGES: /work/.cache/nuget
    DOTNET_USE_POLLING_FILE_WATCHER: "1"
services:
  dev:
    <<: *bancada
  feira:
    <<: *bancada
    command: dotnet run --project Feira --no-launch-profile --urls http://0.0.0.0:8080
    ports:
      - "127.0.0.1:${SONDA_PORT:-5182}:8080"
    healthcheck:
      test: ["CMD", "curl", "--noproxy", "*", "-fsS", "http://127.0.0.1:8080/livros/42"]
      interval: 2s
      timeout: 3s
      retries: 45
```

A chave `&bancada` dá nome às opções comuns. Cada `<<: *bancada` incorpora essas opções. O Compose usará `dev` para comandos curtos e manterá `feira` ativo para receber pedidos. O `init` ajuda a encerrar processos filhos do navegador. O ponto em `.:/work` monta a pasta atual dentro do contêiner. Salvar no editor altera o arquivo que o compilador verá. Os pacotes ficam em `.cache/nuget`, e `bin` e `obj` guardam o resultado das compilações. Eles sobrevivem ao descarte do contêiner. Deixe-os fora do controle de versão.

**Arquivo `.gitignore`**

```text
bin/
obj/
.cache/
etapas/
.env
```

No Linux, o sistema compara números de usuário e grupo para decidir quem pode escrever nessa montagem. `id -u` e `id -g` obtêm os seus. `export` compartilha os valores com o Compose. Se as variáveis estiverem ausentes, o YAML assume 1000 para ambas. Repita a exportação ao abrir um terminal para os comandos completos.

```bash
# Máquina A
export DEV_UID="$(id -u)" DEV_GID="$(id -g)"
docker compose build
docker compose run --rm -T dev dotnet --version
docker compose run --rm dev bash
```

`build` fabrica as imagens. `run` inicia uma instância para um comando, `--rm` descarta essa instância quando ele termina e `-T` dispensa o terminal virtual. Espere `10.0.405`. Para explorar, omitimos `-T` e entramos no Bash do serviço. Confira o caminho e o usuário, depois saia.

```bash
# dev
pwd
id
ls -nd /work
test -w /work && echo "Escrita permitida"
exit
```

Procure `/work`, o UID e a mensagem `Escrita permitida`. A primeira coluna numérica de dono em `ls -nd` indica quem pode criar arquivos se só o dono tiver permissão de escrita. Em uma instalação comum, espere o UID do seu usuário. Sem escrita, confira primeiro a pasta compartilhada e os números usados no Compose.

Se usa Docker rootless, sua pasta pode aparecer como `0:0` dentro do contêiner. Apenas se esse for o mapeamento observado e a gravação tiver falhado, execute `export DEV_UID=0 DEV_GID=0` na máquina, na mesma sessão. Repita a entrada em `dev` e confira a escrita. Ao mudar de terminal, repita a exportação. Para voltar ao cálculo automático do atalho, use `unset DEV_UID DEV_GID`.

Em algumas execuções do SDK 10.0.405, a primeira compilação em um contêiner novo exibe `An issue was encountered verifying workloads`. Reproduzimos o aviso também na imagem oficial. Os componentes opcionais chamados *workloads* não são necessários para as aplicações de console e Web deste livro. Verifique a versão, a saída da compilação e o retorno do teste. Se houver erro de compilação ou falha na prova, investigue-o antes de seguir.

## Um cartaz aponta para o documento, o programa aponta para os dados

O SDK Web fornece o servidor HTTP Kestrel e o conjunto de APIs do ASP.NET Core. Usaremos as [Minimal APIs](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/minimal-apis/overview?view=aspnetcore-10.0) para ver as rotas lado a lado. A configuração abaixo habilita os avisos de referências nulas e as importações mais comuns.

**Arquivo `Feira/Feira.csproj`**

```xml
<Project Sdk="Microsoft.NET.Sdk.Web">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>
</Project>
```

Comece lendo os dois `MapGet`. Cada um associa um caminho a uma função chamada quando alguém pede uma leitura por GET. A restrição `:int` faz o roteador aceitar um número inteiro naquele segmento. Somente o livro 42 pertence à pequena coleção. O 43 permite observar o comportamento de uma ficha ausente.

**Arquivo `Feira/Program.cs`**

```csharp
var app = WebApplication.CreateBuilder(args).Build();

app.MapGet("/api/livros/{id:int}", (int id) =>
    id == 42
        ? Results.Ok(new { id, titulo = "A terceira margem" })
        : Results.NotFound());

app.MapGet("/livros/{id:int}", (int id, HttpRequest pedido, HttpResponse resposta) =>
{
    resposta.Headers["X-Alvo"] = $"{pedido.Path}{pedido.QueryString}";
    return Results.Content($$"""
        <!doctype html>
        <html lang="pt-BR">
        <meta charset="utf-8">
        <title>Feira de livros</title>
        <link rel="icon" href="data:,">
        <h1>Feira de livros</h1>
        <p id="ficha" role="status">Consultando…</p>
        <script>
        async function carregar() {
            const ficha = document.querySelector("#ficha")
            try {
                const r = await fetch("/api/livros/{{id}}")
                if (!r.ok) {
                    ficha.textContent = "Ficha indisponível (" + r.status + ")"
                    return
                }
                const livro = await r.json()
                ficha.textContent = livro.titulo
            } catch {
                ficha.textContent = "Falha ao obter os dados"
            }
        }
        carregar()
        </script>
        </html>
        """, "text/html");
});

app.Run();
```

Percorra o código com o número 43. O servidor encaixa o inteiro em `{{id}}`. Em uma string bruta de C# iniciada com dois cifrões, as chaves simples do JavaScript continuam literais. O navegador recebe `fetch("/api/livros/43")` e resolve esse caminho na mesma origem, mantendo esquema, nome e porta. A consulta do cartaz não é copiada. Para verificar o primeiro alvo, acrescentamos `X-Alvo`, um cabeçalho didático produzido a partir do caminho e da consulta que o ASP.NET recebeu. Ele não é uma captura dos bytes na rede. Evite repetir consultas arbitrárias em cabeçalhos ou logs de uma aplicação pública.

Por que testar `r.ok` antes de `r.json()`? Um 404 ainda é uma resposta HTTP. A [API Fetch](https://developer.mozilla.org/en-US/docs/Web/API/Fetch_API/Using_Fetch#checking_response_status) entrega essa resposta ao programa. Se tentássemos interpretar um corpo vazio como JSON, o erro de leitura ocultaria a causa. O ramo `catch` reúne problemas de transporte e de interpretação por enquanto. A mensagem sozinha não distingue os dois.

## Confira o que o painel realmente perguntou

```bash
# Máquina A
docker compose up -d --wait --force-recreate feira
docker compose run --rm -T dev curl -si 'http://feira:8080/livros/43?origem=cartaz#ficha'
docker compose run --rm -T dev curl -si http://feira:8080/api/livros/43
docker compose run --rm -T dev curl -si http://feira:8080/api/livros/42
```

`up` inicia o serviço em segundo plano com `-d`. `--wait` aguarda a verificação de saúde. `--force-recreate` recria o contêiner mesmo se apenas o código na pasta montada mudou. `dotnet run` compila o projeto indicado, ignora perfis pessoais com `--no-launch-profile` e escuta em todas as interfaces IPv4 do contêiner na porta 8080. A porta 5182 foi publicada apenas no endereço local da máquina. Se já estiver ocupada, escolha outra com `export SONDA_PORT=15182` e repita o `up`. O endereço interno continua igual.

O verificador automático usa `curl --noproxy '*' -fsS` a cada dois segundos. A opção `-f` trata erros HTTP como falhas do comando, `-s` tira o medidor de progresso e `-S` preserva mensagens de erro. O verificador pede `/livros/42`. Ele nunca executa o JavaScript. Já nas três consultas manuais queremos inspecionar os cabeçalhos com `-i`, inclusive os de uma resposta 404. As aspas protegem caracteres especiais do Bash.

| Recurso | Código | O que buscar |
| --- | --- | --- |
| Documento 43 | 200 | `X-Alvo: /livros/43?origem=cartaz` e o código de `fetch` |
| Ficha 43 | 404 | Nenhum livro no corpo |
| Ficha 42 | 200 | `{"id":42,"titulo":"A terceira margem"}` |

Confira a diferença entre o resultado HTTP e o código devolvido ao terminal. Execute as linhas separadamente no Bash interativo. `$?` guarda o estado do último comando. Observe-o imediatamente.

```bash
# Máquina A
docker compose run --rm -T dev curl --fail -sS http://feira:8080/api/livros/43
echo "$?"
```

Desta vez, espere 22. Sem `--fail`, o curl conseguiu transferir a resposta 404 e terminou com zero. Em ambos os casos a ficha continua ausente.

## Verifique a experiência de Lia

Abra uma aba limpa para cada caso. Instale o observador de respostas **antes** da navegação para capturar também o documento. Em vez de dormir um segundo e torcer, espere o texto provisório mudar. Cinco segundos é o limite do ensaio local. O teste falha se os alvos, os códigos, o fragmento na barra, a visibilidade ou o título discordarem. O ícone embutido evita outra consulta ao servidor.

**Arquivo `testes/tela.cjs`**

```js
const { chromium } = require("playwright")
const assert = require("node:assert/strict")

async function verificar() {
    const navegador = await chromium.launch()
    try {
        for (const [id, status, texto] of [
            [42, 200, "A terceira margem"],
            [43, 404, "Ficha indisponível (404)"]
        ]) {
            const aba = await navegador.newPage()
            const alvo = "/livros/" + id + "?origem=cartaz"
            const api = "/api/livros/" + id
            const pedidos = []
            const respostas = []
            aba.on("request", r => pedidos.push(r.url()))
            aba.on("response", r => {
                const url = new URL(r.url())
                respostas.push([url.pathname + url.search, r.status()])
            })
            const doc = await aba.goto("http://feira:8080" + alvo + "#ficha")
            await aba.waitForFunction(() =>
                document.querySelector("#ficha").textContent !== "Consultando…",
                null, { timeout: 5000 })
            const visivel = await aba.locator("#ficha").innerText()
            console.log(respostas, visivel)
            assert.equal(doc.headers()["x-alvo"], alvo)
            assert.equal(new URL(aba.url()).hash, "#ficha")
            assert.deepEqual(respostas, [[alvo, 200], [api, status]], "par documento/ficha")
            assert.deepEqual(pedidos, ["http://feira:8080" + alvo, "http://feira:8080" + api],
                "pedidos iniciados até a leitura da ficha")
            assert.equal(await aba.locator("#ficha").isVisible(), true)
            assert.equal(visivel, texto)
            await aba.close()
        }
    } finally {
        await navegador.close()
    }
}
verificar().catch(erro => { console.error(erro); process.exitCode = 1 })
```

```bash
# Máquina A
docker compose run --rm -T dev node testes/tela.cjs
docker compose logs feira
```

O primeiro comando executa o teste no navegador sem janela. `logs` consulta os registros do serviço. O [manual do curl](https://curl.se/docs/manpage.html) detalha os códigos de saída das medições anteriores. Localize as linhas `Request finished`. Há tráfego adicional do monitor. As duas abas devem mostrar estes pares e o processo precisa sair com zero.

```text
[ [ '/livros/42?origem=cartaz', 200 ], [ '/api/livros/42', 200 ] ] A terceira margem
[ [ '/livros/43?origem=cartaz', 200 ], [ '/api/livros/43', 404 ] ] Ficha indisponível (404)
```

O programa da página pede a ficha. Fora dela, o Node acompanha o que o navegador faz. O evento `request` registra cada pedido iniciado e `response` registra a chegada dos cabeçalhos da resposta. Um pedido interrompido pode aparecer só na primeira lista. Até a leitura da tela, esperamos dois pedidos, um pelo documento e outro pelos dados, e uma resposta para cada um. Se amanhã a página ganhar imagens externas, filtre pelo tipo de recurso ou pelos caminhos que importam. Uma mudança de decoração não deveria quebrar uma prova sobre livros.

O painel estava certo sobre a entrega de um documento. Lia também tinha razão sobre a ficha. Uma sondagem barata do HTML é útil para descobrir rapidamente se o servidor aceita trabalho. Para detectar a falha de Lia, acrescente uma visita a uma ficha conhecida e confira o texto final. Executar um navegador em toda checagem consome mais memória. Eu manteria os dois sinais separados e ajustaria a frequência conforme o custo de perder uma falha.

## Encerre e retome sem instalar nada na máquina

```bash
# Máquina A
docker compose down
docker compose up -d --wait --force-recreate feira
docker compose run --rm -T dev node testes/tela.cjs
```

`down` encerra os serviços e a rede deste projeto. Os arquivos montados ficam. A API tem um livro fixo no código e nenhum dado pessoal. Se mudar o Dockerfile, rode `docker compose build` antes de subir de novo. Se mudar somente o teste, basta executá-lo outra vez.

Para editar continuamente, pare o serviço com `docker compose down` e, opcionalmente, use o modo de observação no primeiro terminal. `--service-ports` publica as portas também no contêiner avulso, `--use-aliases` torna `feira` acessível na rede e `--no-hot-reload` solicita novo processo após mudanças. A variável de polling no YAML ajuda a perceber arquivos salvos em uma pasta compartilhada.

```bash
# Máquina A
docker compose run --rm --service-ports --use-aliases feira dotnet watch --project Feira --no-hot-reload run --no-launch-profile --urls http://0.0.0.0:8080
```

Na **Máquina B**, após a mensagem de escuta, repita o comando de teste. Para depurar, altere temporariamente o título, salve, aguarde a recompilação e observe a divergência. Restaure o título, confira a recuperação e pressione Ctrl+C na Máquina A. Volte ao modo normal com o `up` anterior. Os dois modos disputariam a mesma porta.

## Construa o atalho agora que conhece o caminho

Crie o arquivo sem extensão na raiz. O Bash muda para a pasta do próprio script. `shift` retira o nome da ação. `"$@"` entrega os argumentos restantes, um por um, mesmo se contiverem espaços. `exec` substitui o script pelo processo solicitado. A automação receberá o mesmo erro que receberia ao executar Compose diretamente.

**Arquivo `m`**

```bash
#!/usr/bin/env bash
set -eu
cd "$(dirname "$0")"
export DEV_UID="${DEV_UID:-$(id -u)}" DEV_GID="${DEV_GID:-$(id -g)}"
acao=${1:-help}
if (( $# )); then shift; fi
dev() { exec docker compose run --rm -T dev "$@"; }

case "$acao" in
  help) echo "build | up | logs | tela | curl | dotnet | shell | down" ;;
  build) exec docker compose build "$@" ;;
  up) exec docker compose up -d --wait --force-recreate feira "$@" ;;
  logs) exec docker compose logs feira "$@" ;;
  tela) dev node testes/tela.cjs "$@" ;;
  curl) dev curl --noproxy '*' "$@" ;;
  dotnet) dev dotnet "$@" ;;
  shell) exec docker compose run --rm dev bash "$@" ;;
  down) exec docker compose down "$@" ;;
  *) echo "Comando desconhecido. Use ./m help" >&2; exit 2 ;;
esac
```

```bash
# Máquina A
chmod +x m
./m help
./m dotnet --version
./m tela
./m curl -si 'http://feira:8080/livros/43?origem=cartaz#ficha'
```

O atalho preserva os IDs que você exportou. A forma `${DEV_UID:-$(id -u)}` usa o número do usuário da sessão quando a variável está vazia ou ausente. O verificador e o atalho `curl` usam `--noproxy '*'` para manter os pedidos do laboratório fora de um proxy configurado na máquina.

`chmod +x` permite executar o arquivo. Daqui em diante, escolha a forma longa **ou** a curta. `./m build` prepara as imagens, `./m up` recria o servidor, `./m logs` consulta os registros e `./m down` encerra o laboratório. `./m shell` abre um Bash. A ação `dotnet` deixa a CLI inteira disponível. Ao estudar outra opção de `dotnet run`, experimente-a sem criar um novo atalho. No Windows, use o terminal Bash com integração do Docker, por exemplo no WSL.

## Quebre uma página saudável

Use o editor para duplicar a pasta do projeto sem `bin`, `obj` ou `.cache`. Abra a cópia em outro terminal e use um nome de projeto e uma porta próprios. `COMPOSE_PROJECT_NAME` separa os serviços da bancada principal. Mantenha as variáveis apenas nesse terminal. No arquivo `Feira/Program.cs` da cópia, troque somente `fetch("/api/livros/{{id}}")` por `fetch("/api/livros/43")`.

```bash
# Máquina B, na cópia
export COMPOSE_PROJECT_NAME=sonda-erro01 SONDA_PORT=15183
./m up
./m tela
```

O monitor permanece saudável, mas a prova do 42 termina com código 1 e `par documento/ficha`. Antes de mexer no servidor, leia os dois caminhos impressos. O cliente trocou o identificador. Restaure a expressão original, recrie o serviço, execute a prova e encerre somente a cópia.

```bash
# Máquina B, após corrigir o arquivo
./m up
./m tela
./m down
```

## Agora tente sem olhar o gabarito

1. Mude apenas `#ficha` para `#preco` no endereço passado ao curl. Depois mude `?origem=cartaz` para `?origem=email`. Qual mudança aparece em `X-Alvo`? Use o cabeçalho para conferir sua previsão.
2. Uma escola monitora o HTML do boletim. O aluno vê o nome da escola e as notas nunca aparecem. Descreva dois testes que separam indisponibilidade dos dados de falha na apresentação. Defenda uma frequência para cada um e diga o que faria você revê-la.

### Depois da tentativa

Apenas a troca da consulta altera o cabeçalho. Um fragmento diferente pode mudar a navegação dentro do documento sem mudar o pedido ao servidor. Se o próprio script ler o fragmento e enviá-lo em um novo pedido, será outra comunicação.

Na escola, consulte uma ficha fictícia e valide o conteúdo da resposta. Abra o boletim com um navegador e confira uma nota conhecida na tela. Uma API correta com erro de apresentação passa na primeira prova e falha na segunda. Para detectar defeitos de acesso, use o mesmo perfil autorizado em ambas. Se a escola começar a trocar o código da interface várias vezes ao dia, vale antecipar o teste mais caro para cada mudança.

Antes de fechar, explique em voz alta por que um único endereço produziu dois resultados. Na aula seguinte vamos deslocar o mesmo curl entre dois contêineres. Será que `localhost` continua apontando para o mesmo lugar?

[Voltar ao sumário](Sum%C3%A1rio.md)
