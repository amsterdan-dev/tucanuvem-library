# 1. O caminhão que voltou sem dar ré

Nara tem três anotações no aparelho. A do pátio foi feita às 14h. A da estrada, às 15h. A da fila foi feita às 13h30, mas só chegou às 16h. Antes de abrir o editor, escreva a resposta para duas perguntas. Qual foi a notícia mais recente que o servidor recebeu? Qual é a posição mais recente que conhecemos?

As respostas divergem porque há mais de um relógio. Tempo do evento é o que o sensor declarou para o acontecimento. Tempo de ingestão é quando o sistema recebeu a notícia. A lista neste primeiro ensaio representa a ordem de chegada. O valor dentro de cada item representa o relógio da observação. Ainda não existe um relógio físico de telefone na bancada.

![Acompanhe a ordem de chegada até a bifurcação. A pergunta sobre o instante medido leva a uma posição diferente da última mensagem recebida.](imagens/aula01.png)

Acompanhe a ordem de chegada até a bifurcação. A pergunta sobre o instante medido leva a uma posição diferente da última mensagem recebida.

## A oficina vazia

Separe uma pasta chamada `rastro` e abra um terminal Bash dentro dela. Use Docker com Compose v2 ou posterior, editor de texto e conexão para baixar as imagens e o pacote da primeira compilação. No Windows, uma opção é Bash no WSL com a integração do Docker Desktop. Guarde os arquivos em UTF-8 com finais de linha LF. Nos títulos de arquivo, copie só o bloco imediatamente abaixo. Crie o diretório `aulas` agora.

```bash
docker version
docker compose version
mkdir -p aulas
```

O primeiro comando precisa mostrar também o servidor. Se aparecer só o cliente, inicie o Docker. Confira o contexto com `docker context show`. Use só o Docker local de estudo. O Compose dá um nome a cada conjunto de serviços, inclusive ao volume do banco. Crie um nome para esta cópia e anote o que aparecer.

```bash
sufixo=$(docker run --rm --network none mcr.microsoft.com/dotnet/sdk:10.0.405 cat /proc/sys/kernel/random/uuid)
export COMPOSE_PROJECT_NAME="rastro-${sufixo:?}"
echo "$COMPOSE_PROJECT_NAME"
```

Em outra janela ou ao retomar, volte à pasta e rode `export COMPOSE_PROJECT_NAME="NOME_ANOTADO"` substituindo o exemplo pelo nome que guardou. Confira com `echo "$COMPOSE_PROJECT_NAME"`. Gere outro identificador apenas para criar uma bancada separada.

O arquivo do projeto escolhe o SDK da Web e a versão do .NET. O Npgsql é o componente que envia comandos SQL ao PostgreSQL e traz o resultado para o C#. Chamamos esse componente de provedor de dados. A trava registra as versões resolvidas. O modo travado interrompe a preparação se a lista de dependências mudar sem revisão.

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
      POSTGRES_DB: rastro
    volumes:
      - banco:/var/lib/postgresql
    healthcheck:
      test: ["CMD-SHELL","pg_isready -U postgres -d rastro -h 127.0.0.1"]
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
      PG: Host=db;Database=rastro;Username=postgres;Maximum Pool Size=6;Include Error Detail=false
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

Antes de escrever a aplicação, localize as duas áreas de trabalho. Em `/livro` aparecem os arquivos do computador, montados somente para leitura. A compilação usa cópias em `/home/app`. O contêiner `db` guarda o banco em um volume separado. Isso permite descartar o ambiente de compilação sem apagar o diário.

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

O programa descobre as classes que herdam de `Etapa` e aplica as definições de tabelas na ordem das aulas. Um esquema é um espaço de nomes dentro do banco. Cada experiência recebe um nome novo, construído pelo programa. É o único tipo de identificador interpolado aqui. Ao fim, `finally` remove somente esse esquema. Já `api` escolhe `terminal` e o mantém. Não procure no banco permanente as linhas descartadas pelo teste. Na validação completa verificamos se cada número de 1 a 40 aparece uma única vez entre essas classes. Durante a construção, basta ter os arquivos até a aula que você escolheu.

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
    Mesa.Exigir(aulas.Select(e => e.Numero).SequenceEqual(Enumerable.Range(1,40)),
        "a edição exige uma etapa de cada número, de 01 a 40");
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

`montar` seleciona os arquivos pelo número. O intervalo começa em 01 e não admite buracos. Na pasta gravável, `dotnet build --no-restore` usa a restauração da imagem. O contêiner descartável evita sobras de aulas posteriores. Para estudar uma versão anterior, encerre a execução atual e rode o número desejado novamente. Ao pedir uma etapa, um salto na numeração interrompe a montagem com código 3. Por exemplo, se o arquivo da aula 10 vier logo depois do 08, confira o nome e a presença do 09 antes de repetir.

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
if [[ $modo == validar && ${#fontes[@]} != 40 ]]; then
  echo "Para validar a edição inteira, complete as 40 aulas. Para uma etapa, use aula NN." >&2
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
  if ! [[ $n =~ ^[0-9]{2}$ ]] || ((10#$n != anterior + 1)); then
    printf 'Esperava a aula %02d e encontrei %s. Confira a sequência em aulas/.\n' "$((anterior+1))" "$nome" >&2
    exit 3
  fi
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

`Marco` transforma minutos contados desde a meia-noite em instantes de um dia fictício com deslocamento zero. O minuto 840 representa 14h e 810 representa 13h30. A leitura carrega uma identidade de mensagem, uma identidade de carga, a posição e uma temperatura em décimos de grau Celsius. O tipo `DateTimeOffset` guarda um instante com deslocamento em relação ao UTC. Por enquanto assumimos que os relógios são confiáveis e que os instantes não empatam.

No termo `Decimos` vamos guardar décimos de grau. O número 45 representa 4,5 °C e zero representa uma medição real. A marca `[property: JsonRequired]` exige a presença do campo no JSON. No próximo capítulo vamos enviar um pedido incompleto e descobrir por que o tipo `int`, sozinho, não expressa esse compromisso.

Há outra informação que o aparelho precisa mandar. Se ele registrar 12h e o porto registrar 15h, precisamos saber de qual relógio cada um está falando. `RelogioJson` olha o texto antes que ele vire uma data do .NET. Primeiro confere se o leitor reconhece uma data. Depois exige a indicação de UTC (`Z`) ou uma diferença como `-03:00`, além do horário. Por fim conta as casas depois do ponto, descontando o sufixo do fuso. Vamos testar o motivo do limite de seis no capítulo 3.

O atributo `JsonConverter` aplica a regra à propriedade `Instante`. Na leitura, uma representação inválida lança `JsonException`. Na escrita, o cliente de testes deixa o .NET formatar a data. Os três registros da experiência inicial são criados diretamente no código. A passagem por JSON começa quando fizermos os pedidos HTTP.

### Arquivo `aulas/01Relogio.cs`

```csharp
using System.Text.Json.Serialization;

public sealed class RelogioJson : JsonConverter<DateTimeOffset>
{
    public override DateTimeOffset Read(ref Utf8JsonReader reader, Type tipo, JsonSerializerOptions opcoes)
    {
        if (reader.TokenType!=JsonTokenType.String || !reader.TryGetDateTimeOffset(out var valor))
            throw new JsonException("instante inválido");
        var texto=reader.GetString()!;
        var zona=texto.EndsWith('Z') ? 1 :
            texto.Length>=6 && (texto[^6] is '+' or '-') && texto[^3]==':' ? 6 : 0;
        if (zona==0 || !texto.Contains('T')) throw new JsonException("falta o deslocamento");
        var ponto=texto.IndexOf('.');
        if (ponto>=0 && texto.Length-zona-ponto-1>6)
            throw new JsonException("use até seis casas de segundo");
        return valor;
    }

    public override void Write(Utf8JsonWriter writer, DateTimeOffset valor, JsonSerializerOptions opcoes) =>
        writer.WriteStringValue(valor);
}

public record Leitura(string Id,string Carga,
    [property: JsonConverter(typeof(RelogioJson))] DateTimeOffset Instante,string Ponto,
    [property: JsonRequired] int Decimos);

public sealed class Relogio() : Etapa(1, "estrada", "fila")
{
    public static Leitura Marco(string id,string carga,int minuto,string ponto,int decimos=45) =>
        new(id,carga,new DateTimeOffset(2026,12,20,0,0,0,TimeSpan.Zero)
            .AddMinutes(minuto),ponto,decimos);

    public override Task<string> Medir(Mesa mesa, bool risco)
    {
        var pacote = new[] { Marco("a","R1",840,"patio"),
            Marco("b","R1",900,"estrada"), Marco("c","R1",810,"fila") };
        var ultima = risco ? pacote.Last() : pacote.MaxBy(m => m.Instante)!;
        return Task.FromResult(ultima.Ponto);
    }
}
```

## Antes de conferir

Guarde sempre uma cópia com extensão `.bak` fora da árvore antes de modificar uma aula. Faça a mudança no arquivo original, rode o teste correspondente e depois restaure o conteúdo. Duas fontes com o mesmo número atrapalham a montagem. `./m erro` significa que a meta da experiência deve ser contrariada. Às vezes provocamos um defeito. Em outras, mudamos o dado para conferir uma fronteira, com o programa funcionando corretamente. O que precisa bater é a explicação do resultado. `Last` escolhe o último elemento da coleção. `MaxBy` encontra o elemento com maior instante. O defeito confunde as duas operações. A notícia da fila é importante para a história e pode conter uma temperatura perigosa. Tentar resolver a tela simplesmente jogando a notícia fora destruiria essa evidência.

Execute cada linha separadamente. A segunda deve terminar com o código 42. A terceira reconstrói o cenário limpo. Use `echo $?` logo após o erro, antes de outro comando. Em um script com `set -e`, trate esse retorno de forma explícita como faz `montar`.

```bash
docker compose run --rm -T dev bash montar aula 01
docker compose run --rm -T dev bash montar erro 01
docker compose run --rm -T dev bash montar aula 01
```

```text
01 OK | estrada | alvo estrada
01 DIVERGIU | fila | alvo estrada
01 OK | estrada | alvo estrada
```

## O mesmo terminal com menos digitação

Se quiser explorar a ferramenta, rode `docker compose run --rm -T dev dotnet --help`. Para uma sessão interativa use `docker compose run --rm dev bash` sem `-T`. Dentro dela, explore `ls /livro` e `dotnet build --help`. Volte com `exit`. A imagem contém o SDK e a restauração. A cópia compilada pertence à execução que chamou `montar`.

```bash
docker compose exec -T db psql -U postgres -d rastro -v ON_ERROR_STOP=1 -c 'select current_database()'
docker compose down
```

Reserve `validar` para a [conferência final](Montagem%20A%20-%20Confer%C3%AAncia%20e%20retomada.md). Ele exige as 40 aulas e verifica a sequência antes de executar o conjunto integrado. Enquanto monta o projeto, use `aula NN`, `erro NN` e `aula NN` para conferir a etapa atual. A consulta deve mostrar `rastro`. `down` remove os serviços e preserva o volume. Na próxima aula `run` iniciará o banco novamente.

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
  sql) docker compose exec -T db psql -U postgres -d rastro -v ON_ERROR_STOP=1 "$@" ;;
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

O nome `erro` indica que a observação deve divergir da previsão inicial. Às vezes mudamos um algoritmo, outras vezes apenas os dados. Trocar um valor inválido por um válido pode mudar 400 para 201 e continuar sendo um comportamento correto. O sinal 42 só confirma a variação descrita naquela aula. Leia sempre o que mudou entre os dois ensaios.

As outras formas curtas são `./m erro 01`, `./m shell` e `./m api`. Se o sistema de arquivos não conservar o bit de execução, chame `bash m aula 01`. Não misture os arquivos deste percurso com os do pacote de conferência.

## Agora é com você

E se o celular estiver adiantado dois dias? Defenda uma decisão para o mapa e outra para quem investiga o aparelho.

## Uma forma de conferir

Mantenha o relato e o instante de recepção, mas separe observações com desvio excessivo até verificar o dispositivo. Um limite deve levar em conta rede, manutenção e relógios reais. A melhor comparação não corrige sozinha uma hora falsa. O próximo passo é guardar o que chegou de uma forma que nos permita investigar depois.

[Instantes, datas e fusos no PostgreSQL](https://www.postgresql.org/docs/18/datatype-datetime.html) · [Tempo do evento e tolerância a atraso](https://learn.microsoft.com/pt-br/azure/stream-analytics/stream-analytics-time-handling)

---

[Sumário](Sum%C3%A1rio.md) · [Uma linha para cada notícia](02%20-%20Uma%20linha%20para%20cada%20not%C3%ADcia.md)
