# 3. Uma vaga para dois pedidos

Sábado, meio-dia em UTC. Uma bancada de manutenção, duas bicicletas, um único horário de início. Bia recebe a confirmação e a conexão cai antes que o celular mostre o recibo. Caio aperta o botão quase ao mesmo tempo. Quando Bia tenta de novo, como distinguir um pedido novo de uma confirmação perdida?

Escreva a sequência de respostas que aceitaria se Bia tivesse vencido. Guarde a resposta. Em breve vamos usá-la como critério para bloquear uma entrega.

## O contrato que deve sobreviver à troca

Trabalharemos com horários pontuais, sempre em minutos inteiros. Não calculamos duração nem sobreposição de intervalos. Cada ensaio abre uma oficina fictícia com um identificador novo. Assim podemos repetir a mesma disputa sem limpar a agenda anterior. Cada celular cria um identificador de pedido **antes** de enviar e o reutiliza ao tentar novamente.

| Acontecimento | Resposta | Linhas novas |
| --- | --- | --- |
| Primeira gravação válida | 201 com o pedido | 1 |
| Mesmo identificador e mesmo conteúdo aceito | 200 com o pedido | 0 |
| Outro pedido pelo horário ocupado | 409 | 0 |
| Identificador aceito reutilizado com outra hora | 409 | 0 |
| Nome vazio | 400 | 0 |

Chamamos de idempotente a operação cujo efeito pretendido permanece igual nas repetições. Os códigos de resposta podem mudar. Nosso acordo cobre pedidos aceitos nesta agenda sem exclusões. Se amanhã permitirmos cancelamento, precisaremos decidir por quanto tempo guardar a identidade de uma solicitação cancelada.

Um cadeado no processo protegeria só aquele processo. Durante a virada, duas versões poderão receber pedidos. Ambas precisam encontrar a mesma decisão no recurso que compartilham.

**Arquivo `db/inicio.sql`**

```sql
\getenv chave VIRADA_CHAVE
CREATE ROLE balcao LOGIN PASSWORD :'chave';
CREATE TABLE agenda (
    oficina uuid NOT NULL,
    pedido uuid NOT NULL,
    cliente text NOT NULL CHECK (length(cliente) BETWEEN 1 AND 60),
    horario timestamptz NOT NULL,
    PRIMARY KEY (oficina, pedido),
    UNIQUE (oficina, horario)
);
GRANT SELECT, INSERT ON agenda TO balcao;
```

A chave primária protege a identidade do pedido dentro da oficina. A outra restrição única protege a vaga. Faça o exercício de remover mentalmente uma por vez. Sem a primeira, o mesmo número serviria para duas reservas em horas diferentes. Sem a segunda, Bia e Caio ganhariam dois recibos válidos para a mesma hora.

## A primeira inicialização

Parta do capítulo 2 com os serviços parados. O script acima roda pelo `psql` da imagem PostgreSQL na criação do banco. `\getenv` lê a variável no processo de inicialização e `:'chave'` a trata como valor literal SQL. A conexão da aplicação terá apenas leitura e inserção na tabela.

**Em `compose.yaml`, substitua**

```yaml
    environment:
      HOME: /tmp
      NUGET_PACKAGES: /work/.cache/nuget
      DOTNET_NOLOGO: "1"
      DOTNET_CLI_TELEMETRY_OPTOUT: "1"
      DOTNET_USE_POLLING_FILE_WATCHER: "1"
  api:
    image: mcr.microsoft.com/dotnet/aspnet:10.0.16
    user: "1654:1654"
    working_dir: /app
    volumes:
      - ./saida:/app:ro
    command: ["dotnet", "Virada.dll", "servir"]
    healthcheck:
      test: ["CMD", "dotnet", "Virada.dll", "conferir", "http://127.0.0.1:8080", "dev"]
      interval: 4s
      timeout: 5s
      retries: 5
```

**Por**

```yaml
      - chaves:/chaves:ro
    environment:
      HOME: /tmp
      NUGET_PACKAGES: /work/.cache/nuget
      DOTNET_NOLOGO: "1"
      DOTNET_CLI_TELEMETRY_OPTOUT: "1"
      DOTNET_USE_POLLING_FILE_WATCHER: "1"
  api:
    image: mcr.microsoft.com/dotnet/aspnet:10.0.16
    user: "1654:1654"
    working_dir: /app
    volumes:
      - ./saida:/app:ro
      - chaves:/chaves:ro
    depends_on:
      db:
        condition: service_healthy
    command: ["dotnet", "Virada.dll", "servir"]
    healthcheck:
      test: ["CMD", "dotnet", "Virada.dll", "pronta", "http://127.0.0.1:8080"]
      interval: 4s
      timeout: 5s
      retries: 5
  db:
    image: postgres:18.7-alpine
    environment:
      POSTGRES_DB: oficina
    volumes:
      - dados:/var/lib/postgresql
      - chaves:/chaves
      - ./db/inicio.sql:/docker-entrypoint-initdb.d/01.sql:ro
    entrypoint:
      - sh
      - -ec
      - |
        export POSTGRES_PASSWORD="$$(cat /proc/sys/kernel/random/uuid)"
        if [ ! -s /chaves/api ]; then
          cat /proc/sys/kernel/random/uuid > /chaves/api
          chmod 444 /chaves/api
        fi
        export VIRADA_CHAVE="$$(cat /chaves/api)"
        exec docker-entrypoint.sh postgres
    healthcheck:
      test: ["CMD", "pg_isready", "-h", "127.0.0.1", "-U", "postgres", "-d", "oficina"]
      interval: 2s
      timeout: 3s
      retries: 15
volumes:
  chaves:
  dados:
```

O primeiro início gera uma senha aleatória de laboratório para a aplicação. O volume `chaves` guarda o arquivo correspondente e permite que os processos de teste e de atendimento o leiam. Os dois cifrões deixam o shell do contêiner fazer a expansão. A senha administrativa de inicialização é separada. O banco usa o diretório de dados da imagem 18 e escuta apenas na rede do projeto.

É um compromisso para uma máquina de estudo sob seu controle. Quem tiver acesso ao volume pode ler a chave. Não compartilhe a bancada com código não confiável. Em um serviço real, restrinja a distribuição, audite acessos e planeje a rotação. [Secrets do Compose](https://docs.docker.com/compose/how-tos/use-secrets/) permitem conceder um arquivo por serviço quando ele já existe fora do contêiner. Aqui queremos começar sem preparar esse arquivo na máquina.

Mantenha `dados` e `chaves` juntos. O SQL de inicialização só roda na criação. Trocar o arquivo de senha depois disso não altera a credencial gravada. Se quiser recomeçar sem perder nada, atribua outro nome a `COMPOSE_PROJECT_NAME` antes de subir a bancada. Volte ao nome anterior para reencontrar os dados. Evite remover volumes para diagnosticar um erro de conexão.

## O que a API promete

**Em `Virada/Virada.csproj`, substitua**

```xml
</Project>
```

**Por**

```xml
  <ItemGroup>
    <PackageReference Include="Npgsql" Version="10.0.4" />
  </ItemGroup>
</Project>
```

Npgsql é o driver que conversa com o PostgreSQL. Uma fonte de dados por processo administra conexões reutilizáveis. Os valores dos parâmetros viajam separados da consulta. A aplicação converte os horários para UTC e exige minutos inteiros antes de gravar, evitando diferenças de precisão na comparação de recibos.

**Arquivo `Virada/Agenda.cs`**

```csharp
using Npgsql;

record Pedido(Guid Oficina, Guid Id, string? Cliente, DateTimeOffset Horario);

static class Agenda
{
    public static WebApplication Criar(string endereco)
    {
        var builder = WebApplication.CreateBuilder();
        builder.Logging.SetMinimumLevel(LogLevel.Warning);
        var banco = new NpgsqlConnectionStringBuilder
        {
            Host = builder.Configuration["DB_HOST"] ?? "db",
            Database = "oficina",
            Username = "balcao",
            Password = File.ReadAllText("/chaves/api").Trim(),
            Timeout = 2,
            CommandTimeout = 2
        };
        builder.Services.AddSingleton(_ => NpgsqlDataSource.Create(banco.ConnectionString));
        var app = builder.Build();
        app.Urls.Add(endereco);
        app.MapGet("/versao", () => Results.Text(Identidade.Versao));
        app.MapGet("/viva", () => Results.Ok());
        app.MapGet("/pronta", Pronta);
        app.MapPost("/agendamentos", Reservar);
        return app;
    }

    static async Task<IResult> Pronta(NpgsqlDataSource db, CancellationToken ct)
    {
        try
        {
            await using var cmd = db.CreateCommand("SELECT 1 FROM agenda LIMIT 1");
            await cmd.ExecuteScalarAsync(ct);
            return Results.Ok();
        }
        catch (Exception e) when (e is NpgsqlException or TimeoutException)
        {
            return Results.StatusCode(503);
        }
    }

    static async Task<IResult> Reservar(Pedido p, NpgsqlDataSource db, CancellationToken ct)
    {
        if (p.Oficina == Guid.Empty || p.Id == Guid.Empty ||
            string.IsNullOrWhiteSpace(p.Cliente) || p.Cliente.Length > 60 ||
            p.Horario == default || p.Horario.Ticks % TimeSpan.TicksPerMinute != 0)
            return Results.BadRequest();

        await using var gravar = db.CreateCommand("""
            INSERT INTO agenda (oficina, pedido, cliente, horario)
            VALUES ($1, $2, $3, $4) ON CONFLICT DO NOTHING
            """);
        gravar.Parameters.AddWithValue(p.Oficina);
        gravar.Parameters.AddWithValue(p.Id);
        gravar.Parameters.AddWithValue(p.Cliente);
        gravar.Parameters.AddWithValue(p.Horario.UtcDateTime);
        if (await gravar.ExecuteNonQueryAsync(ct) == 1)
            return Results.Json(p, statusCode: 201);

        await using var ler = db.CreateCommand("""
            SELECT 1 FROM agenda WHERE oficina = $1 AND pedido = $2
                AND cliente = $3 AND horario = $4
            """);
        ler.Parameters.AddWithValue(p.Oficina);
        ler.Parameters.AddWithValue(p.Id);
        ler.Parameters.AddWithValue(p.Cliente);
        ler.Parameters.AddWithValue(p.Horario.UtcDateTime);
        return await ler.ExecuteScalarAsync(ct) is null ? Results.Conflict() : Results.Ok(p);
    }
}
```

Percorra o caminho de Caio. A tentativa de inserção encontra o horário de Bia. O [tratamento de conflito do PostgreSQL](https://www.postgresql.org/docs/18/sql-insert.html) deixa o comando terminar sem inserir. A consulta seguinte procura **todos** os dados de Caio e não encontra a linha. Ele recebe 409. A mesma consulta encontra o pedido de Bia quando ela repete o envio.

Por que dois comandos separados? Na disputa, a inserção pode esperar a decisão de outra transação. Na configuração padrão de [Read Committed](https://www.postgresql.org/docs/18/transaction-iso.html), uma nova consulta pode ver o resultado já confirmado. Uma única consulta que lê com a visão inicial pode deixar de enxergar justamente a linha que causou o conflito. Nosso raciocínio depende de não haver alterações nem remoções entre os comandos. As duas instruções usam transações implícitas e podem até usar conexões distintas.

Há três perguntas operacionais. `/viva` comprova que o processo atende. `/versao` identifica a revisão. `/pronta` executa uma leitura com a credencial da API mesmo quando a agenda está vazia. Um erro de conexão tratado resulta em 503. A leitura detecta tabela ausente e permissão de consulta perdida, mas continua passando se faltar o direito de inserir. A prova de escrita vem agora.

## A mesma prova de dois lugares

Dora quer usar o número do pedido aceito, no mesmo horário. Se conferirmos só o número e o instante, ela receberá uma reserva de outra pessoa. Por isso o ensaio muda só o nome para provocar um `409`. Um nome em branco responderia a outra pergunta. Ele já é inválido antes de conferir a reserva.

Agora faça o contrário. Mantenha o nome e escreva o meio-dia UTC como nove da manhã no deslocamento UTC−03. `ToOffset` muda a representação e preserva o instante. Repetir o identificador deve recuperar a reserva. Um novo identificador tenta ocupar o mesmo horário e recebe `409`. Acrescente um segundo com um identificador novo. Desta vez o próprio horário viola a regra de minutos inteiros e deve receber `400`.

**Arquivo `Virada/Ensaio.cs`**

```csharp
static class Ensaio
{
    public static async Task<int> Pronta(string origem)
    {
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(4) };
        try
        {
            using var resposta = await http.GetAsync($"{origem}/pronta");
            Console.WriteLine($"pronta={(int)resposta.StatusCode}");
            return resposta.StatusCode == System.Net.HttpStatusCode.OK ? 0 : 14;
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException)
        {
            Console.Error.WriteLine("Prontidão sem resposta");
            return 14;
        }
    }

    public static async Task<int> Provar(string origem)
    {
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(8) };
        var turno = new DateTimeOffset(2030, 1, 5, 12, 0, 0, TimeSpan.Zero);
        var a = new Pedido(Guid.NewGuid(), Guid.NewGuid(), "Bia", turno);
        var b = a with { Id = Guid.NewGuid(), Cliente = "Caio" };
        Console.WriteLine($"oficina={a.Oficina}");

        async Task<int> Enviar(Pedido pedido)
        {
            using var r = await http.PostAsJsonAsync($"{origem}/agendamentos", pedido);
            if (r.IsSuccessStatusCode && await r.Content.ReadFromJsonAsync<Pedido>() != pedido)
                throw new InvalidOperationException("Recibo divergente");
            return (int)r.StatusCode;
        }

        var dupla = await Task.WhenAll(Enviar(a), Enviar(b));
        Console.WriteLine($"Bia={dupla[0]} Caio={dupla[1]}");
        if (!dupla.Order().SequenceEqual([201, 409])) return 15;
        var aceito = dupla[0] == 201 ? a : b;
        var repetir = await Enviar(aceito);
        var alterar = await Enviar(aceito with { Horario = turno.AddHours(1) });
        var invalido = await Enviar(aceito with { Cliente = "" });
        Console.WriteLine($"repetir={repetir} alterar={alterar} inválido={invalido}");
        if ((repetir, alterar, invalido) != (200, 409, 400)) return 15;
        var nome = await Enviar(aceito with { Cliente = "Dora" });
        var local = aceito with { Horario = turno.ToOffset(TimeSpan.FromHours(-3)) };
        int mesmo = await Enviar(local);
        int outro = await Enviar(local with { Id = Guid.NewGuid() });
        int segundo = await Enviar(aceito with { Id = Guid.NewGuid(), Horario = turno.AddSeconds(1) });
        Console.WriteLine($"nome={nome} instante={mesmo} outro={outro} segundo={segundo}");
        return (nome, mesmo, outro, segundo) == (409, 200, 409, 400) ? 0 : 15;
    }
}
```

`Task.WhenAll` aguarda os dois envios iniciados sem esperar a resposta do primeiro. Permite sobreposição, sem garantir um entrelaçamento específico no banco. A restrição garante a exclusividade inclusive se a execução acabar em série. A prova verifica o conteúdo do recibo e aceita qualquer vencedor. Somente depois escolhe qual requisição repetir.

**Em `Virada/Program.cs`, substitua**

```csharp
if (args is ["versao", var esperada]) return Identidade.Conferir(esperada);

if (args is ["servir"])
{
    var builder = WebApplication.CreateBuilder();
    var app = builder.Build();
    app.MapGet("/versao", () => Results.Text(Identidade.Versao));
    await app.RunAsync("http://0.0.0.0:8080");
    return 0;
}

if (args is ["conferir", var origem, var alvo])
    return await Sonda.Conferir(origem, alvo);

Console.Error.WriteLine("Uso: versao valor | servir | conferir origem alvo");
return 2;
```

**Por**

```csharp
if (args is ["versao", var esperada]) return Identidade.Conferir(esperada);
if (args is ["conferir", var origem, var alvo]) return await Sonda.Conferir(origem, alvo);
if (args is ["pronta", var url]) return await Ensaio.Pronta(url);
if (args is ["provar", var destino]) return await Ensaio.Provar(destino);

if (args is ["servir"])
{
    await using var app = Agenda.Criar("http://0.0.0.0:8080");
    await app.RunAsync();
    return 0;
}

if (args is ["provar"])
{
    await using var app = Agenda.Criar("http://127.0.0.1:0");
    await app.StartAsync();
    try
    {
        var local = app.Urls.Single();
        if (await Ensaio.Pronta(local) != 0) return 14;
        if (await Sonda.Conferir(local, Identidade.Versao) != 0) return 13;
        return await Ensaio.Provar(local);
    }
    finally { await app.StopAsync(); }
}

Console.Error.WriteLine("Uso: versao valor | servir | conferir origem alvo | pronta origem | provar [origem]");
return 2;
```

Sem endereço, `provar` inicia o Kestrel em uma porta livre de loopback, descobre o endereço depois de `StartAsync` e encerra o servidor no bloco `finally`. Com endereço, testa um processo já em execução. A primeira forma isola problemas da aplicação. A segunda acrescenta a rede e a configuração do serviço implantado. A partir daqui, suba o banco antes de usar também `servir`, pois a aplicação precisa do arquivo de chave.

```bash
# Máquina A
docker compose config -q
docker compose run --rm -T dev dotnet publish Virada -c Release -o /work/saida
docker compose up -d --wait --wait-timeout 60 db
docker compose up -d --no-deps --force-recreate --wait --wait-timeout 45 api
docker compose run --rm -T dev dotnet /work/saida/Virada.dll provar
docker compose run --rm -T dev dotnet /work/saida/Virada.dll provar http://api:8080
docker compose exec -T db sh -ec 'export PGPASSWORD="$(cat /chaves/api)"; exec psql -X -h 127.0.0.1 -U balcao -d oficina -v ON_ERROR_STOP=1 "$@"' sh -c 'SELECT oficina, cliente, horario FROM agenda ORDER BY oficina;'
```

A primeira subida prepara o banco. A segunda substitui somente a API com `--no-deps`. O terminal SQL lê a chave dentro do contêiner do banco. Cada linha do resultado deve corresponder a um identificador de oficina impresso no ensaio, com o nome que recebeu 201. Em uma bancada nova serão duas linhas após os dois comandos. Uma das nossas execuções devolveu o seguinte trecho, com retorno zero.

```text
Bia=409 Caio=201
repetir=200 alterar=409 inválido=400
nome=409 instante=200 outro=409 segundo=400
```

## Interrompa a dependência

```bash
# Máquina A
docker compose stop db
docker compose run --rm -T dev dotnet /work/saida/Virada.dll conferir http://api:8080 dev
docker compose run --rm -T dev dotnet /work/saida/Virada.dll pronta http://api:8080
echo "$?"
docker compose start db
docker compose up -d --wait --wait-timeout 60 db
docker compose up -d --no-deps --force-recreate --wait --wait-timeout 45 api
docker compose run --rm -T dev dotnet /work/saida/Virada.dll pronta http://api:8080
```

A identificação ainda responde. A leitura deve produzir `pronta=503` e o verificador sai com 14. Ao recuperar o banco e recriar a API, espere `pronta=200` e zero. Se vir “sem resposta”, não conclua que o servidor enviou 503. Confira o estado dos dois serviços e repita a consulta de versão. O [guia de verificações de integridade](https://learn.microsoft.com/en-us/aspnet/core/host-and-deploy/health-checks?view=aspnetcore-10.0) explica por que reiniciar todos os processos durante uma indisponibilidade do banco pode agravar o incidente.

**Em `m`, substitua**

```bash
  help) echo "versao | servir | publicar | subir | conferir | dotnet | shell | down" ;;
  publicar) dev dotnet publish Virada -c Release -o /work/saida ;;
  subir) exec docker compose up -d --force-recreate --wait --wait-timeout 45 api ;;
```

**Por**

```bash
  help) echo "versao | servir | publicar | subir | conferir | pronta | provar | sql | dotnet | shell | down" ;;
  pronta) dev dotnet /work/saida/Virada.dll pronta "$@" ;;
  provar) dev dotnet /work/saida/Virada.dll provar "$@" ;;
  sql) exec docker compose exec -T db sh -ec 'export PGPASSWORD="$(cat /chaves/api)"; exec psql -X -h 127.0.0.1 -U balcao -d oficina -v ON_ERROR_STOP=1 "$@"' sh "$@" ;;
  publicar) dev dotnet publish Virada -c Release -o /work/saida ;;
  subir)
    docker compose up -d --wait --wait-timeout 60 db
    exec docker compose up -d --no-deps --force-recreate --wait --wait-timeout 45 api ;;
```

```bash
# Máquina A
./m subir
./m pronta http://api:8080
./m provar
./m provar http://api:8080
./m sql -c 'SELECT oficina, cliente, horario FROM agenda ORDER BY oficina;'
```

## Sua vez

A retirada de `INSERT` mantém o indicador verde. Escolha entre escrever uma reserva a cada quatro segundos e executar uma prova em uma oficina descartável antes de promover uma revisão. Anote qual risco permanece e que evidência mudaria sua decisão.

### Depois da tentativa

Eu manteria a consulta frequente barata e usaria a prova de escrita em um ambiente isolado com permissões equivalentes. Escrever continuamente em produção exige política de limpeza e pode interferir nas métricas da oficina. Um ensaio isolado deixa escapar diferenças de configuração do ambiente final. Se esse risco predominar, um teste sintético em uma oficina reservada e monitorada pode ser justificável. Para Bia, a melhor evidência ainda é o recibo coerente com uma única linha persistida.

[Voltar ao sumário](Sum%C3%A1rio.md)
