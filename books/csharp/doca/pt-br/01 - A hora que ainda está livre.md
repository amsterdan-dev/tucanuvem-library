# 1. A hora que ainda está livre

São 13h40. Lia pede a Bruno, da portaria, que olhe o quadro das 14h. Não há nome escrito. Bruno pode dizer que há uma vaga. Pode prometer que a vaga será dela?

A resposta muda entre o instante da consulta e o da confirmação. Vamos separar esses dois compromissos desde o primeiro desenho. Uma consulta repetida não deve tomar a vaga. Uma reserva precisa produzir algo que o próximo atendente veja. Nosso recorte é um único cais em um dia de operação, com horas inteiras de 0 a 23. Amanhã exigirá outra chave.

## A oficina vazia

Separe uma pasta chamada `doca` e abra um terminal Bash dentro dela. Use Docker com Compose v2 ou posterior, editor de texto e conexão para baixar as imagens e o pacote da primeira compilação. No Windows, uma opção é Bash no WSL com a integração do Docker Desktop. Guarde os arquivos em UTF-8 com finais de linha LF. Nos títulos de arquivo, copie só o bloco imediatamente abaixo. Crie o diretório `aulas` agora.

```bash
docker version
docker compose version
mkdir -p aulas
```

O primeiro comando precisa mostrar também o servidor. Se aparecer só o cliente, inicie o Docker. Confira o contexto com `docker context show`. Use só o Docker local de estudo. O Compose dá um nome a cada conjunto de serviços, inclusive ao volume do banco. Crie um nome para esta cópia e anote o que aparecer.

```bash
sufixo=$(docker run --rm --network none mcr.microsoft.com/dotnet/sdk:10.0.405 cat /proc/sys/kernel/random/uuid)
export COMPOSE_PROJECT_NAME="doca-${sufixo:?}"
echo "$COMPOSE_PROJECT_NAME"
```

Em outra janela ou ao retomar, volte à pasta e rode `export COMPOSE_PROJECT_NAME="NOME_ANOTADO"` substituindo o exemplo pelo nome que guardou. Confira com `echo "$COMPOSE_PROJECT_NAME"`. Gere outro identificador apenas para criar uma bancada separada.

O arquivo do projeto escolhe o SDK da Web e a versão do .NET. O Npgsql é o componente que envia comandos SQL ao PostgreSQL e traz o resultado para o C#. Chamamos esse componente de provedor de dados. O segundo arquivo registra quais versões foram resolvidas. A restauração em modo travado interrompe a preparação se a lista de dependências mudar sem revisão.

### Arquivo `Terminal.csproj`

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
    <PackageReference Include="Npgsql" Version="10.0.4" />
  </ItemGroup>
</Project>
```

### Arquivo `packages.lock.json` · sem quebra final

```json
{
  "version": 1,
  "dependencies": {
    "net10.0": {
      "Npgsql": {
        "type": "Direct",
        "requested": "[10.0.4, )",
        "resolved": "10.0.4",
        "contentHash": "m2VCpcU9MKD8lLxTn+YaNIRWd+Gz3y/9wIaM+2ifDF24xZ2Kvvjx4CDB2BIgobr1Gj6a/gsdmfz1sQ+kmd7liw=="
      }
    }
  }
}
```

Salve a chave de fechamento como último caractere do arquivo de trava, sem uma linha adicional. O editor pode acrescentar uma quebra automaticamente. Isso não muda a resolução, mas muda a comparação byte a byte da edição.

O Docker envia apenas o projeto e a trava para construir a imagem. Uma alteração de aula reaproveita a restauração. O usuário `app` compila em sua própria pasta no contêiner. Editamos as fontes no computador e as montamos somente para leitura em `/livro`.

### Arquivo `.dockerignore`

```text
*
!Terminal.csproj
!packages.lock.json
```

### Arquivo `Dockerfile`

```dockerfile
FROM mcr.microsoft.com/dotnet/sdk:10.0.405
ENV DOTNET_NOLOGO=1 DOTNET_CLI_TELEMETRY_OPTOUT=1 HOME=/home/app PATH="/home/app/tools:${PATH}"
USER app
WORKDIR /home/app
COPY --chown=app:app Terminal.csproj packages.lock.json ./
RUN dotnet restore --locked-mode
WORKDIR /livro
```

### Arquivo `compose.yaml`

```yaml
services:
  db:
    image: postgres:18.7-alpine
    environment:
      POSTGRES_HOST_AUTH_METHOD: trust
      POSTGRES_DB: doca
    volumes:
      - banco:/var/lib/postgresql
    healthcheck:
      test: ["CMD-SHELL","pg_isready -U postgres -d doca -h 127.0.0.1"]
      interval: 2s
      timeout: 3s
      retries: 40
  dev:
    build: .
    user: app
    working_dir: /livro
    init: true
    volumes:
      - .:/livro:ro
    mem_limit: 640m
    memswap_limit: 640m
    cpus: 2
    environment:
      DOTNET_PROCESSOR_COUNT: 2
      DOTNET_USE_POLLING_FILE_WATCHER: 1
      PG: Host=db;Database=doca;Username=postgres;Maximum Pool Size=6;Include Error Detail=false
    depends_on:
      db:
        condition: service_healthy
networks:
  default:
    internal: false
volumes:
  banco:
```

`db` aceita conexões sem senha dentro da rede própria desse laboratório. O volume preserva o cluster. Não exponha a porta do banco, não conecte outra aplicação à rede nem use dados reais. O modo de desenvolvimento aceita publicação em loopback. Na conferência editorial a rede fica interna, sem a prática manual. A verificação de saúde espera o PostgreSQL aceitar conexões TCP. O limite de seis conexões vale para o conjunto reutilizável da aplicação. Os pedidos excedentes esperam. Não confunda esse número com o total de usuários que podem chegar.

```bash
docker compose build dev
docker compose run --rm -T dev dotnet --version
```

Espere `10.0.405`. O primeiro comando restaura pela rede durante a construção. O segundo roda com a rede de estudo, abre mão de um terminal interativo com `-T` e remove o contêiner temporário no fim. Uma falha no download pede verificação da conexão e nova construção. Preserve a trava. Veja [quais opções pertencem a compose run](https://docs.docker.com/reference/cli/docker/compose/run/).

Faça uma pausa. Por enquanto temos a oficina, ainda sem aplicação. O contêiner `dev` enxerga os arquivos editados no computador em `/livro`, mas só pode lê-los. A compilação usará cópias em `/home/app`. Se o compilador escrever `bin` no computador, confira onde você executou o comando. O contêiner `db` guarda os dados em outro lugar, um volume. É por isso que podemos descartar um contêiner de compilação sem apagar a agenda.

## Como a prova observa o programa

Leia o próximo arquivo em dois passos. `Etapa` exige o número e dois sinais diferentes, o da condição desejada e o do experimento que a contraria. `Mesa` oferece um cliente HTTP e uma segunda forma de observar a aplicação pelo banco. `Exigir` aborta a experiência se a condição de partida for falsa. Uma conexão perdida não pode valer como prova de uma recusa de negócio.

`Banco` abre conexões curtas a partir da mesma fonte. `Mudar` devolve a quantidade de linhas afetadas e `Ler` busca a primeira coluna da primeira linha. Reservamos `-` para ausência nas consultas que precisam distinguir esse caso. Evite esse atalho se o próprio domínio admitir esse valor. Os marcadores `$1` e `$2` indicam valores separados do texto SQL na ordem em que foram fornecidos. Consulte [a explicação do Npgsql](https://www.npgsql.org/doc/basic-usage.html).

### Arquivo `Mesa.cs`

```csharp
public abstract class Etapa(int numero, string esperado, string defeito)
{
    public int Numero => numero;
    public string Esperado => esperado;
    public string Defeito => defeito;
    public virtual int[] Substitui => [];
    public virtual string Sql => "";
    public virtual void Mapear(WebApplication app, Banco db) { }
    public abstract Task<string> Medir(Mesa mesa, bool risco);
}

public sealed record Mesa(HttpClient Http, Banco Db)
{
    public async Task<int> Post(string rota, object pedido)
    {
        using var resposta = await Http.PostAsJsonAsync(rota, pedido);
        return (int)resposta.StatusCode;
    }
    public static void Exigir(bool condicao, string contexto)
    {
        if (!condicao) throw new InvalidOperationException(contexto);
    }
}

public sealed class Banco(NpgsqlDataSource fonte)
{
    public ValueTask<NpgsqlConnection> Abrir() => fonte.OpenConnectionAsync();

    public static NpgsqlCommand Comando(NpgsqlConnection c, string sql, params object[] dados)
    {
        var cmd = new NpgsqlCommand(sql, c);
        foreach (var valor in dados)
            cmd.Parameters.Add(new NpgsqlParameter { Value = valor });
        return cmd;
    }

    public async Task<int> Mudar(string sql, params object[] dados)
    {
        await using var c = await Abrir();
        await using var cmd = Comando(c, sql, dados);
        return await cmd.ExecuteNonQueryAsync();
    }

    public async Task<string> Ler(string sql, params object[] dados)
    {
        await using var c = await Abrir();
        await using var cmd = Comando(c, sql, dados);
        return (await cmd.ExecuteScalarAsync())?.ToString() ?? "-";
    }
}
```

O programa descobre as classes que herdam de `Etapa` e aplica as definições de tabelas na ordem das aulas. Um esquema é um espaço de nomes dentro do banco. Cada experiência recebe um nome novo, construído pelo programa. É o único tipo de identificador interpolado aqui. Ao fim, `finally` remove somente esse esquema. Já `api` escolhe `terminal` e o mantém. Não procure no banco permanente as linhas descartadas pelo teste. Na validação completa verificamos se cada número de 1 a 35 aparece uma única vez entre essas classes. Durante a construção, basta ter os arquivos até a aula que você escolheu.

No ensaio, o servidor Kestrel escolhe uma porta livre na própria máquina do contêiner. A chamada sai pelo cliente HTTP e entra pela rota de verdade. Quando a aula mede uma regra pura, ela pode usar o método diretamente. O último modo executa as provas compatíveis no conjunto montado. `Substitui` identifica os testes de rotas aposentadas, que continuam valendo na sua etapa original.

### Arquivo `Program.cs`

```csharp
global using Npgsql;
global using System.Net.Http.Json;
global using System.Diagnostics;
global using System.Text.Json;

var aulas = typeof(Etapa).Assembly.GetTypes()
    .Where(t => t.BaseType == typeof(Etapa))
    .Select(t => (Etapa)Activator.CreateInstance(t)!)
    .OrderBy(t => t.Numero).ToArray();
if (args[0] == "validar")
    Mesa.Exigir(aulas.Select(e => e.Numero).SequenceEqual(Enumerable.Range(1,35)),
        "a edição exige uma etapa de cada número, de 01 a 35");
var servir = args[0] == "api";
var falhar = args[0] == "erro";
var esquema = servir ? "terminal" : "ensaio_" + Guid.NewGuid().ToString("N");
var pg = new NpgsqlConnectionStringBuilder(
    Environment.GetEnvironmentVariable("PG") ?? throw new Exception("Falta PG"));
await using var admin = new NpgsqlConnection(pg.ConnectionString);
await admin.OpenAsync();
await new NpgsqlCommand($"create schema if not exists {esquema}", admin).ExecuteNonQueryAsync();
try
{
    pg.SearchPath = esquema;
    await using var fonte = NpgsqlDataSource.Create(pg.ConnectionString);
    var banco = new Banco(fonte);
    var builder = WebApplication.CreateBuilder();
    builder.Logging.SetMinimumLevel(LogLevel.Warning);
    await using var app = builder.Build();
    foreach (var etapa in aulas)
    {
        if (etapa.Sql.Length > 0) await banco.Mudar(etapa.Sql);
        etapa.Mapear(app, banco);
    }
    if (servir)
    {
        Console.WriteLine("API de estudo em 5080");
        await app.RunAsync("http://0.0.0.0:5080");
        return 0;
    }
    app.Urls.Add("http://127.0.0.1:0");
    await app.StartAsync();
    using var http = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
    var mesa = new Mesa(http, banco);
    var substituidas = aulas.SelectMany(e => e.Substitui).ToHashSet();
    var selecionadas = args[0] == "validar" ? aulas.Where(e => !substituidas.Contains(e.Numero)) :
        new[] { aulas.Single(e => e.Numero == int.Parse(args[1])) };
    foreach (var etapa in selecionadas)
    {
        var visto = await etapa.Medir(mesa, falhar);
        var sinal = visto == etapa.Esperado ? "OK" : "DIVERGIU";
        Console.WriteLine($"{etapa.Numero:00} {sinal} | {visto} | alvo {etapa.Esperado}");
        if (falhar && visto == etapa.Defeito && visto != etapa.Esperado) return 42;
        if (falhar || visto != etapa.Esperado) return 1;
    }
    await app.StopAsync();
    return 0;
}
finally
{
    if (!servir)
        await new NpgsqlCommand($"drop schema {esquema} cascade", admin).ExecuteNonQueryAsync();
}
```

`montar` seleciona os arquivos pelo número. O intervalo começa em 01 e não admite buracos. Na pasta gravável, `dotnet build --no-restore` usa a restauração da imagem. O contêiner descartável evita sobras de aulas posteriores. Para estudar uma versão anterior, encerre a execução atual e rode o número desejado novamente.

### Arquivo `montar`

```bash
set -euo pipefail
cd /home/app
modo=${1:?use aula, erro, validar ou api}
limite=${2:-}
case "$modo" in
  erro|aula) [[ $limite =~ ^[0-9]{2}$ ]] || exit 2 ;;
  validar|api) limite=99 ;;
  *) exit 2 ;;
esac
fontes=(/livro/aulas/*.cs)
if [[ $modo == validar && ${#fontes[@]} != 35 ]]; then
  echo "Para validar a edição inteira, complete as 35 aulas. Para uma etapa, use aula NN." >&2
  exit 3
fi
cp /livro/*.cs .
compilar(){
  dotnet build --no-restore -v:q -clp:ErrorsOnly
}
rodar(){
  dotnet bin/Debug/net10.0/Terminal.dll "$@"
}
anterior=0
for fonte in "${fontes[@]}"; do
  nome=${fonte##*/}
  n=${nome:0:2}
  [[ $n =~ ^[0-9]{2}$ ]] && ((10#$n == anterior + 1)) || exit 3
  anterior=$((10#$n))
  cp "$fonte" .
  if [[ $modo == validar ]]; then
    compilar
    rodar aula "$n"
    rc=0
    rodar erro "$n" || rc=$?
    [[ $rc == 42 ]] || exit 4
    rodar aula "$n"
  elif [[ $n == "$limite" ]]; then
    compilar
    rodar "$modo" "$n"
    exit
  fi
done
if [[ $modo == api || $modo == validar ]]; then
  compilar
  exec dotnet bin/Debug/net10.0/Terminal.dll "$modo"
else
  echo "Falta o arquivo da aula $limite" >&2
  exit 3
fi
```

## A primeira decisão do projeto

O quadro ganha uma linha por compromisso. A ausência de linha significa vaga livre. A chave primária impede repetir a hora, e `unique` impede cadastrar a carga duas vezes. `exists` encerra a busca quando encontra uma linha. No caminho `/agenda/14`, o servidor converte o último trecho em inteiro e só escolhe essa rota dentro do intervalo. O cliente recebe uma palavra. Nenhum nome de motorista cruza essa fronteira.

### Arquivo `aulas/01Painel.cs`

```csharp
public sealed class Painel() : Etapa(1, "livre", "404")
{
    public override string Sql => """
        create table if not exists agenda(
            hora int primary key check(hora between 0 and 23),
            carga text unique not null,
            empresa text not null,
            estado text not null default 'reservada',
            versao int not null default 1)
        """;

    public override void Mapear(WebApplication app, Banco db)
    {
        app.MapGet("/agenda/{hora:int:range(0,23)}", async (int hora) =>
            await db.Ler("select case when exists(select from agenda where hora=$1) then 'ocupada' else 'livre' end", hora));
    }

    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        using var r = await mesa.Http.GetAsync(risco ? "/agenda/24" : "/agenda/14");
        return r.IsSuccessStatusCode ? await r.Content.ReadAsStringAsync() : ((int)r.StatusCode).ToString();
    }
}
```

## Antes de conferir

Na primeira chamada não há linhas. A segunda experiência procura a hora 24. A restrição da rota elimina o candidato antes da consulta. Um 404 aqui significa que não há rota correspondente. Para devolver uma explicação detalhada em 400, aceitaríamos o inteiro e validaríamos o limite dentro do manipulador. O que um aplicativo de atendimento deveria distinguir?

Execute cada linha separadamente. A segunda deve terminar com o código 42. A terceira reconstrói o cenário limpo. Use `echo $?` logo após o erro, antes de outro comando. Em um script com `set -e`, trate esse retorno de forma explícita como faz `montar`.

```bash
docker compose run --rm -T dev bash montar aula 01
docker compose run --rm -T dev bash montar erro 01
docker compose run --rm -T dev bash montar aula 01
```

```text
01 OK | livre | alvo livre
01 DIVERGIU | 404 | alvo livre
01 OK | livre | alvo livre
```

## O mesmo terminal com menos digitação

Se quiser explorar a ferramenta, rode `docker compose run --rm -T dev dotnet --help`. Para uma sessão interativa use `docker compose run --rm dev bash` sem `-T`. Dentro dela, explore `ls /livro` e `dotnet build --help`. Volte com `exit`. A imagem contém o SDK e a restauração. A cópia compilada pertence à execução que chamou `montar`.

```bash
docker compose exec -T db psql -U postgres -d doca -v ON_ERROR_STOP=1 -c 'select current_database()'
docker compose down
```

Reserve `validar` para a [conferência final](Montagem%20A%20-%20Confer%C3%AAncia%20e%20retomada.md). Ele exige as 35 aulas e verifica a sequência antes de executar o conjunto integrado. Enquanto monta o projeto, use `aula NN`, `erro NN` e `aula NN` para conferir a etapa atual. A consulta deve mostrar `doca`. `down` remove os serviços e preserva o volume. Na próxima aula `run` iniciará o banco novamente.

O modo persistente é opcional. Se quiser acessar a API pelo computador, use `docker compose run --rm -T --name "$COMPOSE_PROJECT_NAME-api" -p 127.0.0.1:5080:5080 dev bash montar api`. O servidor ocupa o terminal. Em outro terminal, volte à pasta, exporte o mesmo nome anotado e use `docker stop "$COMPOSE_PROJECT_NAME-api"` para encerrá-lo e depois `docker compose down` na pasta do projeto. O script usa `exec` depois de compilar para que o processo .NET receba o sinal de parada. Interromper o cliente do Compose com Ctrl+C pode deixar o serviço ativo.

Abra uma única bancada interativa por vez. Se o nome já estiver em uso, identifique a execução com `docker ps` antes de começar. Encerre apenas a sua. Os ensaios automáticos usam portas internas e nomes próprios. As rotas da prática são abertas, destinadas a dados fictícios. No capítulo final vamos fazer as requisições dentro do Docker, sem publicar a porta.

Agora economize digitação. Além de conferir se você exportou o nome, o script encaminha os argumentos. A forma `"$@"` preserva inclusive um argumento com espaços. Você ainda pode usar a CLI completa e abrir um shell.

### Executável `m`

```bash
#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")"
acao=${1:-ajuda}
if (($#)); then shift; fi
if [[ $acao != ajuda ]]; then
  : "${COMPOSE_PROJECT_NAME:?exporte o nome da bancada antes de usar m}"
fi
case "$acao" in
  aula|erro|validar) docker compose run --rm -T dev bash montar "$acao" "$@" ;;
  api) docker compose run --rm -T --name "$COMPOSE_PROJECT_NAME-api" -p 127.0.0.1:5080:5080 dev bash montar api ;;
  dotnet) docker compose run --rm -T dev dotnet "$@" ;;
  shell) docker compose run --rm dev bash "$@" ;;
  sql) docker compose exec -T db psql -U postgres -d doca -v ON_ERROR_STOP=1 "$@" ;;
  down) docker compose down ;;
  *) echo './m aula NN | erro NN | validar | api | dotnet ... | shell | sql ... | down' >&2; exit 2 ;;
esac
```

```bash
chmod +x m
./m dotnet --version
./m aula 01
./m sql -c 'select current_database()'
./m down
```

Os testes abrem uma área nova do banco para cada execução. Essa área se chama esquema. Ao sair, o programa remove o esquema temporário, até quando a prova falha. Para inspecionar o que um ensaio gravou, faça a consulta em `Medir` antes de retornar. A API que você deixa aberta para explorar usa o esquema `terminal`. Procurar nele as linhas do teste levaria a uma conclusão errada.

As outras formas curtas são `./m erro 01`, `./m shell` e `./m api`. Se o sistema de arquivos não conservar o bit de execução, chame `bash m aula 01`. Não misture os arquivos deste percurso com os do pacote de conferência.

## Agora é com você

Se o cais quiser abrir outro portão às 14h, troque apenas o caminho da consulta no papel. Seria suficiente para reservar duas cargas?

## Uma forma de conferir

Não. A chave primária ainda representa uma vaga por hora. Para portões que realmente descarregam em paralelo, a identidade precisa incluir portão e hora. Se os portões desembocam na mesma vaga, ampliar a chave cria uma promessa falsa. Desenhe o recurso físico antes de desenhar o endereço.

[Como o ASP.NET Core escolhe um manipulador de rota](https://learn.microsoft.com/pt-br/aspnet/core/fundamentals/minimal-apis/route-handlers?view=aspnetcore-10.0) · [Comandos, conexões e parâmetros no Npgsql](https://www.npgsql.org/doc/basic-usage.html)

---

[Sumário](Sum%C3%A1rio.md) · [Dois nomes no quadro](02%20-%20Dois%20nomes%20no%20quadro.md)
