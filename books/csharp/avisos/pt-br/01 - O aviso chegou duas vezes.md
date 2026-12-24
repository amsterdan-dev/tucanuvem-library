# 1. O aviso chegou duas vezes

Nina pede que uma empresa envie o aviso. A empresa aceita o pedido às nove. Um instante depois, o programa da clínica para. Às nove e um, o aviso ainda aparece como pendente. O que a empresa anotou nesse minuto?

Vamos chamar a empresa de **provedor**. A clínica fará o papel de cliente. O provedor deste laboratório é outro programa nosso. Ele registra o envio para que possamos contá-lo sem mandar mensagens a pessoas reais.

Guarde sua resposta. Hoje vamos observar o mesmo pedido do outro lado da conexão. No fim do capítulo, você conseguirá produzir **duas respostas de sucesso e contar quantos efeitos elas representam**.

## Uma pasta vazia e dois terminais

Use um editor, Bash como usuário comum e Docker com Compose para contêineres Linux. Reserve acesso à internet para as imagens e os pacotes. Abra uma pasta vazia chamada `avisos`. Salve os arquivos em UTF-8, com final de linha LF. Crie as subpastas indicadas pelo caminho. No terminal da máquina, trabalhe na raiz dessa pasta. Não é preciso instalar .NET.

O código ficará visível dos dois lados. As ferramentas ficam na imagem, que podemos reconstruir. O cache sobrevive em um volume. Evite incluir configurações pessoais e saídas de compilação no controle de versão.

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

O SDK fica fixo para que a CLI reconheça o mesmo formato de solução e use o mesmo executor de testes. A imagem traz `curl` e `jq` para conversar com a API. Reservamos Python para a conferência editorial. O diretório compartilhado `/state` permite criar uma pasta privada para o usuário da bancada. O `ENTRYPOINT` prepara essa pasta e transfere o controle para o comando recebido.

**Arquivo `global.json`**

```json
{
  "sdk": { "version": "10.0.405", "rollForward": "disable" },
  "test": { "runner": "Microsoft.Testing.Platform" }
}
```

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

Monte o diretório atual em `/work`. O processo `sleep` mantém a bancada disponível entre comandos. Publicamos a porta só no loopback. Mais adiante o servidor vai escutar nela.

**Arquivo `compose.yaml`**

```yaml
name: avisos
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
      - "127.0.0.1:${AVISOS_PORT:-5580}:5580"
volumes:
  perfil:
```

Na primeira sessão, escolha um nome exclusivo. Repita os dois `export` em cada novo terminal. Se a porta estiver ocupada, escolha outra em `AVISOS_PORT` e refaça o `up`. O endereço dentro do contêiner continua usando 5580. Crie o `.env` uma única vez nesta pasta nova. Os IDs evitam que o SDK escreva arquivos como root no Linux.

```bash
# Máquina
export COMPOSE_PROJECT_NAME=avisos-estudo
export AVISOS_PORT=5580
printf 'DEV_UID=%s\nDEV_GID=%s\n' "$(id -u)" "$(id -g)" > .env
docker compose up -d --build --wait
docker compose exec dev dotnet --version
docker compose exec dev bash
```

`--build` prepara a imagem, `-d` libera o terminal e `--wait` aguarda o serviço. Espere `10.0.405`. O último comando abre uma sessão na bancada. Confira o caminho e simule a criação de uma biblioteca, inclusive com espaço no nome.

```bash
# dev
pwd
id -u
dotnet new classlib --dry-run -o "meu aviso"
exit
```

Espere `/work`, um ID diferente de zero e a prévia dos arquivos. `--dry-run` mantém nossa pasta livre para criar só o que usaremos.

## O que o provedor promete

Crie uma aplicação web e um projeto xUnit. A solução na raiz ajuda o servidor de teste a localizar o projeto web. `ProjectReference` permite que os testes encontrem `Program`, exposto pela declaração parcial no fim do programa.

**Arquivo `src/Provedor/Provedor.csproj`**

```xml
<Project Sdk="Microsoft.NET.Sdk.Web">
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
    <ProjectReference Include="../../src/Provedor/Provedor.csproj" />
    <PackageReference Include="xunit.v3" Version="4.0.4" />
    <PackageReference Include="Microsoft.AspNetCore.Mvc.Testing" Version="10.0.16" />
  </ItemGroup>
</Project>
```

**Arquivo `Avisos.slnx`**

```xml
<Solution>
  <Project Path="src/Provedor/Provedor.csproj" />
  <Project Path="tests/Checks/Checks.csproj" />
</Solution>
```

Cada POST aceito vale uma tentativa. Para este fornecedor fictício, repetir o mesmo ID, texto e cabeçalho `Idempotency-Key` preserva um efeito. Sem o cabeçalho, cada tentativa aceita produz outro efeito. Trocar o texto ou o modo sob o mesmo ID gera 409. Uma chave divergente, vazia ou repetida gera 400. Só a ausência do cabeçalho seleciona o modo sem chave. Se o envio trouxer o cabeçalho sem valor, por que seria arriscado escolher esse modo por conta do cliente?

**Arquivo `src/Provedor/Program.cs`**

```csharp
var builder = WebApplication.CreateBuilder(args);
builder.Services.ConfigureHttpJsonOptions(o => o.SerializerOptions.AllowDuplicateProperties = false);
var app = builder.Build();

var envios = new Dictionary<Guid, Historico>();
var trava = new object();

app.MapGet("/pronto", () => Results.Ok("avisos"));
app.MapGet("/historico/{id:guid}", (Guid id) =>
{
    lock (trava)
        return envios.TryGetValue(id, out var h) ? Results.Ok(h) : Results.NotFound();
});

app.MapPost("/envios/{id:guid}", (Guid id, Pedido pedido, HttpRequest req) =>
{
    if (id == Guid.Empty || string.IsNullOrWhiteSpace(pedido.Texto))
        return Results.BadRequest();
    var seguro = req.Headers.TryGetValue("Idempotency-Key", out var chave);
    if (seguro && (chave.Count != 1 || chave[0] != id.ToString())) return Results.BadRequest();

    lock (trava)
    {
        if (!envios.TryGetValue(id, out var anterior))
            anterior = new Historico(pedido.Texto, seguro, 0, 0);
        if (anterior.Texto != pedido.Texto || anterior.ComChave != seguro)
            return Results.Conflict();

        var atual = anterior with
        {
            Tentativas = anterior.Tentativas + 1,
            Efeitos = seguro ? 1 : anterior.Efeitos + 1
        };
        envios[id] = atual;
        return Results.Ok(atual);
    }
});

app.Run();

public sealed record Pedido(string Texto);
public sealed record Historico(string Texto, bool ComChave, int Tentativas, int Efeitos);
public partial class Program;
```

O `lock` protege a consulta e a atualização no mesmo processo. `GET /historico/{id}` revela os contadores. Reiniciar este simulador apaga o histórico. Em uma integração real, pergunte por quanto tempo o fornecedor guarda a associação entre a chave e o resultado e como lida com pedidos concorrentes. Veja [a discussão da AWS sobre a intenção do cliente](https://aws.amazon.com/builders-library/making-retries-safe-with-idempotent-APIs/).

## Faça uma previsão

Cubra a coluna `esperado` de cada caso. Se a primeira tentativa teve sucesso, quantos efeitos você encontrará depois da segunda? `WebApplicationFactory` inicia uma aplicação isolada por caso. Consultamos seu histórico depois dos dois POSTs.

**Arquivo `tests/Checks/ProvedorTests.cs`**

```csharp
using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

public class ProvedorTests
{
    [Theory]
    [InlineData(true, 1)]
    [InlineData(false, 2)]
    public async Task ContaTentativasEEfeitos(bool chave, int esperado)
    {
        using var host = new WebApplicationFactory<Program>();
        using var http = host.CreateClient();
        var id = Guid.NewGuid();
        if (chave) http.DefaultRequestHeaders.Add("Idempotency-Key", id.ToString());
        var ct = TestContext.Current.CancellationToken;
        for (int i = 0; i < 2; i++)
        {
            using var r = await http.PostAsJsonAsync($"/envios/{id}", new Pedido("Pronto"), ct);
            r.EnsureSuccessStatusCode();
        }
        var h = await http.GetFromJsonAsync<Historico>($"/historico/{id}", ct);
        Assert.Equal(2, h!.Tentativas);
        Assert.Equal(esperado, h.Efeitos);
        Assert.Equal(chave, h.ComChave);
        if (chave) http.DefaultRequestHeaders.Remove("Idempotency-Key");
        else http.DefaultRequestHeaders.Add("Idempotency-Key", id.ToString());
        using var troca = await http.PostAsJsonAsync($"/envios/{id}", new Pedido("Pronto"), ct);
        Assert.Equal(HttpStatusCode.Conflict, troca.StatusCode);
        Assert.Equal(h, await http.GetFromJsonAsync<Historico>($"/historico/{id}", ct));
    }

    [Fact]
    public async Task RecusaTrocaDeConteudo()
    {
        using var host = new WebApplicationFactory<Program>();
        using var http = host.CreateClient();
        var ct = TestContext.Current.CancellationToken;
        var id = Guid.NewGuid();
        http.DefaultRequestHeaders.Add("Idempotency-Key", id.ToString());
        using var a = await http.PostAsJsonAsync($"/envios/{id}", new Pedido("A"), ct);
        using var b = await http.PostAsJsonAsync($"/envios/{id}", new Pedido("B"), ct);
        Assert.Equal(HttpStatusCode.OK, a.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, b.StatusCode);
        var h = await http.GetFromJsonAsync<Historico>($"/historico/{id}", ct);
        Assert.Equal(new Historico("A", true, 1, 1), h);
    }

    [Fact]
    public async Task RecusaTextoAmbiguoSemEfeito()
    {
        using var host = new WebApplicationFactory<Program>();
        using var http = host.CreateClient();
        var id = Guid.NewGuid();
        var ct = TestContext.Current.CancellationToken;
        using var corpo = new StringContent("""{"texto":"Sala 1","texto":"Sala 2"}""",
            System.Text.Encoding.UTF8, "application/json");
        using var envio = await http.PostAsync($"/envios/{id}", corpo, ct);
        Assert.Equal(HttpStatusCode.BadRequest, envio.StatusCode);
        using var consulta = await http.GetAsync($"/historico/{id}", ct);
        Assert.Equal(HttpStatusCode.NotFound, consulta.StatusCode);
    }

    [Fact]
    public async Task RecusaChaveDiferente()
    {
        using var host = new WebApplicationFactory<Program>();
        host.UseKestrel(0);
        using var http = host.CreateClient();
        var ct = TestContext.Current.CancellationToken;
        var id = Guid.NewGuid();
        string[][] invalidas = [[Guid.NewGuid().ToString()], [""], [id.ToString(), id.ToString()]];
        foreach (var cabecalho in invalidas)
        {
            http.DefaultRequestHeaders.Remove("Idempotency-Key");
            Assert.True(http.DefaultRequestHeaders.TryAddWithoutValidation("Idempotency-Key", cabecalho));
            using var r = await http.PostAsJsonAsync($"/envios/{id}", new Pedido("Oi"), ct);
            Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
        }
        using var consulta = await http.GetAsync($"/historico/{id}", ct);
        Assert.Equal(HttpStatusCode.NotFound, consulta.StatusCode);
    }
}
```

Compile as referências e trate avisos como erros. Reutilize a compilação com `--no-build`. Exija um mínimo de casos também ao filtrar uma classe, para que um nome incorreto apareça como falha.

```bash
# Máquina
docker compose exec dev dotnet build tests/Checks -warnaserror
docker compose exec dev dotnet test --project tests/Checks --no-build --minimum-expected-tests 5
docker compose exec dev dotnet test --project tests/Checks --filter-class ProvedorTests --minimum-expected-tests 1
docker compose down
```

Espere cinco aprovações. Em `RecusaTextoAmbiguoSemEfeito`, um único envio traz duas salas diferentes no campo `texto`. Qual seria o destino correto? Com `AllowDuplicateProperties = false`, a API responde 400 antes de registrar qualquer efeito. A consulta daquele ID deve responder 404. Em `RecusaChaveDiferente`, o teste também envia uma chave vazia e outra repetida. Os dois casos devem resultar em 400 e o histórico deve continuar ausente. Esse teste usa `UseKestrel(0)` antes de criar o cliente para exercitar o cabeçalho vazio em uma requisição HTTP real. O servidor escolhe uma porta local livre no contêiner. Compare com a chamada sem o cabeçalho em `ContaTentativasEEfeitos`. Depois do conflito de texto, releia o pedido original. Devem permanecer o texto A, uma tentativa e um único efeito. Em `ContaTentativasEEfeitos`, mantenha o mesmo ID e texto e inverta apenas a presença da chave depois dos dois envios válidos. Preveja o resultado nos dois sentidos. O 409 deve preservar o histórico completo, inclusive a quantidade de tentativas. `down` encerra a bancada e conserva o volume. Se a compilação não achar `Checks`, confira o caminho e a capitalização no editor.

## Encurte o caminho até a CLI

Crie o script abaixo. Ele volta à própria pasta, separa o comando com `shift` e encaminha cada argumento com `"$@"`. Isso preserva “meu aviso” como um argumento. `-T` dispensa o terminal interativo quando redirecionamos a saída. `set -e` deixa falhas chegarem a quem chamou o script.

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
./m help
./m up
./m dotnet new classlib --dry-run -o "meu aviso"
./m build -warnaserror
./m only ProvedorTests
./m test
```

Use `./m shell` para voltar à sessão com `dotnet` livre. Tente ainda `./m only Ausente` e consulte `echo "$?"` logo depois. O filtro vazio retorna 8 nesta versão. Para investigar um teste, rode `./m test --filter-class ProvedorTests --output Detailed`. Os símbolos de depuração da aplicação ficam junto à DLL em `src/Provedor/bin/Debug/net10.0/Provedor.pdb`. Compare a linha indicada pela falha com a resposta que o teste esperava.

Mantenha `dev` ligado para o capítulo seguinte. Sempre que pausar, use `./m down` e depois `./m up`.

**Desafio.** Troque `Results.Conflict()` por `Results.Ok()`, rode `./m only ProvedorTests` e restaure a linha. Que erro um teste que só conta efeitos deixaria passar?

**Resposta comentada.** O efeito anterior continua intacto, mas quem enviou o novo texto recebe uma confirmação enganosa. `RecusaTrocaDeConteudo` exige 409 e denuncia a troca. Repita a suíte depois de restaurar.

**A seguir** · [2. Quem escolhe a chave](02%20-%20Quem%20escolhe%20a%20chave.md)
