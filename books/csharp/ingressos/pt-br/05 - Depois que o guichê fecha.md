# 5. Depois que o guichê fecha

Feche a API de memória e abra outra. Como provar que a primeira vendeu o 3? O recibo do cliente ajuda na conversa, mas o segundo guichê precisa consultar um registro compartilhado.

Vamos guardar um evento por linha no PostgreSQL. A versão é local à sessão. Você pode ter mil sessões na posição 1. A [chave primária composta](https://www.postgresql.org/docs/18/ddl-constraints.html) recusa dois fatos na mesma posição da mesma sessão. A restrição de unicidade protege também a operação. Nenhuma das duas detecta uma lacuna. Essa tarefa continua no código.

## Quem tem permissão de gravar

Ainda com a configuração do capítulo 4, encerre `watch` com Ctrl+C se ele estiver ativo. Saia do terminal `dev` com `exit` se o abriu. Na máquina, desmonte a bancada antes de acrescentar as chaves ao arquivo local. O contêiner anterior ainda enxerga a pasta inteira até ser removido.

```bash
# Máquina, na raiz do projeto
docker compose down
docker compose ps -aq
```

A segunda linha deve terminar sem listar nenhum contêiner desse projeto. Se aparecer um identificador, confira a pasta e o nome do projeto antes de prosseguir. A opção padrão conserva o volume do perfil.

**Arquivo `db/inicio.sql`**

```sql
\getenv senha BANCO_CHAVE
CREATE ROLE caixa LOGIN PASSWORD :'senha';
CREATE TABLE eventos (
    sessao uuid NOT NULL,
    versao integer NOT NULL CHECK (versao > 0),
    operacao uuid NOT NULL,
    tipo text NOT NULL,
    formato integer NOT NULL CHECK (formato > 0),
    dados jsonb NOT NULL,
    PRIMARY KEY (sessao, versao),
    UNIQUE (sessao, operacao)
);
GRANT SELECT, INSERT ON eventos TO caixa;
CREATE DATABASE provas TEMPLATE ingressos;
```

O inicializador da imagem executa este SQL na primeira criação do volume. `aluno` é o administrador local. O processo da API usa `caixa` com [permissões](https://www.postgresql.org/docs/18/ddl-priv.html) para ler e inserir eventos. Um administrador ainda pode modificar a tabela. Uma aplicação com permissão de inserir também pode inventar um fato inválido. Conceda essa identidade somente a escritores confiáveis.

Criamos `provas` como cópia inicial de `ingressos`. Os bancos seguem independentes. Não coloque dados de clientes em nenhum deles.

**Em `compose.yaml`, substitua**

```yaml
    environment:
      ASPNETCORE_ENVIRONMENT: Development
    volumes:
      - .:/work
```

**Por**

```yaml
    environment:
      ASPNETCORE_ENVIRONMENT: Development
      BANCO_CHAVE: ${BANCO_CHAVE:-}
      Dados: ingressos
    depends_on:
      db:
        condition: service_healthy
    volumes:
      - ./src:/work/src
      - ./tests:/work/tests
      - ./global.json:/work/global.json:ro
      - ./Ingressos.slnx:/work/Ingressos.slnx:ro
```

**Em `compose.yaml`, substitua**

```yaml
    ports:
      - "127.0.0.1:${INGRESSOS_PORT:-5600}:5600"
volumes:
  perfil:
```

**Por**

```yaml
    ports:
      - "127.0.0.1:${INGRESSOS_PORT:-5600}:5600"
  db:
    image: postgres:18.7-alpine
    environment:
      POSTGRES_USER: aluno
      POSTGRES_DB: ingressos
      POSTGRES_PASSWORD: ${ADMIN_CHAVE:-}
      BANCO_CHAVE: ${BANCO_CHAVE:-}
    volumes:
      - dados:/var/lib/postgresql
      - ./db/inicio.sql:/docker-entrypoint-initdb.d/01.sql:ro
    healthcheck:
      test: ["CMD", "pg_isready", "-h", "127.0.0.1", "-U", "aluno", "-d", "ingressos"]
      interval: 2s
      timeout: 4s
      retries: 40
volumes:
  dados:
  perfil:
```

No capítulo 1, `.:/work` nos deixou criar a solução numa pasta vazia. Agora existe uma diferença importante. Vamos guardar duas chaves locais em `.env`. Mesmo que o Compose entregue ao processo só uma delas, o que aconteceria se continuássemos a montar a pasta inteira? Bastaria abrir o arquivo para ler a outra.

Por isso o serviço `dev` monta `src` e `tests` para edição, além de `global.json` e `Ingressos.slnx` para leitura. Se precisar alterar a solução, edite o arquivo pelo editor na máquina. A imagem do capítulo 1 reserva `/work/TestResults` com permissão de escrita. Antes, a montagem completa escondia esse diretório. Agora o executor de testes pode gravar seus relatórios ali, mesmo sem acesso de escrita à raiz de `/work`. Esses relatórios ficam no contêiner. Se estiver voltando de uma edição que não preparava a pasta, inclua `RUN mkdir -m 1777 /work/TestResults` logo depois de `WORKDIR /work` e antes de `USER` em `dev/Dockerfile`. Recrie o serviço com o comando de construção a seguir.

Os atalhos continuam a aceitar comandos livres do SDK. Crie arquivos novos em um dos diretórios montados para escrita se quiser conservá-los. O serviço `dev` recebe só a chave da aplicação. `db` também precisa da chave administrativa para inicializar o volume. A verificação de saúde aguarda o servidor em TCP na rede interna. A máquina continua sem porta publicada para PostgreSQL.

```bash
# Máquina, preserve as duas linhas já existentes em .env
chmod 600 .env
if ! grep -q '^BANCO_CHAVE=.' .env; then
    chave=$(docker run --rm --network none mcr.microsoft.com/dotnet/sdk:10.0.405 cat /proc/sys/kernel/random/uuid)
    printf 'BANCO_CHAVE=%s\n' "$chave" >> .env
fi
if ! grep -q '^ADMIN_CHAVE=.' .env; then
    chave=$(docker run --rm --network none mcr.microsoft.com/dotnet/sdk:10.0.405 cat /proc/sys/kernel/random/uuid)
    printf 'ADMIN_CHAVE=%s\n' "$chave" >> .env
fi
docker compose up -d --build --wait
docker compose exec -T dev sh -ec 'test -n "$BANCO_CHAVE"; test -z "${ADMIN_CHAVE:-}"; test ! -e /work/.env; echo "montagem conferida"'
```

Espere `montagem conferida`. Os testes verificam presença e ausência sem mostrar os valores. Só faça isso na bancada local. Quem administra o Docker ou a pasta na máquina ainda tem acesso ao laboratório.

Os dois valores aleatórios são gerados no Docker. Guarde o arquivo local fora do Git. Essas variáveis servem ao laboratório. Num ambiente compartilhado, use um gestor de segredos. Trocar o valor no arquivo não altera a senha de um papel já criado. Em caso de erro de autenticação, confira se está usando o `.env` correspondente ao volume. Evite recriar o banco como primeiro diagnóstico.

**Em `m`, substitua**

```bash
            (set -C; printf 'DEV_UID=%s\nDEV_GID=%s\n' "$(id -u)" "$(id -g)" > .env)
        fi
        docker compose up -d --build --wait ;;
    down) fixed "$@"; docker compose down ;;
```

**Por**

```bash
            (set -C; printf 'DEV_UID=%s\nDEV_GID=%s\n' "$(id -u)" "$(id -g)" > .env)
        fi
        chmod 600 .env
        if ! grep -q '^BANCO_CHAVE=.' .env; then
            chave=$(docker run --rm --network none mcr.microsoft.com/dotnet/sdk:10.0.405 cat /proc/sys/kernel/random/uuid)
            printf 'BANCO_CHAVE=%s\n' "$chave" >> .env
        fi
        if ! grep -q '^ADMIN_CHAVE=.' .env; then
            chave=$(docker run --rm --network none mcr.microsoft.com/dotnet/sdk:10.0.405 cat /proc/sys/kernel/random/uuid)
            printf 'ADMIN_CHAVE=%s\n' "$chave" >> .env
        fi
        docker compose up -d --build --wait ;;
    down) fixed "$@"; docker compose down ;;
```

```bash
# Máquina
./m up
```

## Da lista para a tabela

**Em `src/Api/Api.csproj`, substitua**

```xml
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>
</Project>
```

**Por**

```xml
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Npgsql" Version="10.0.4" />
  </ItemGroup>
</Project>
```

Usaremos [Npgsql](https://www.npgsql.org/doc/basic-usage.html) diretamente. Queremos enxergar cada comando e o ponto exato de persistência. Uma fonte de dados por configuração mantém o pool de conexões. `await using` libera o leitor e os comandos ao sair do método. O token permite desistir da espera se a requisição for cancelada.

**Arquivo `src/Api/Banco.cs`**

```csharp
using Npgsql;

public sealed class Banco(NpgsqlDataSource fonte)
{
    public static NpgsqlDataSource Abrir(string nome)
    {
        string? chave = Environment.GetEnvironmentVariable("BANCO_CHAVE");
        if (string.IsNullOrWhiteSpace(chave)) throw new InvalidOperationException("Falta BANCO_CHAVE");
        return NpgsqlDataSource.Create(new NpgsqlConnectionStringBuilder
        {
            Host = "db", Database = nome, Username = "caixa", Password = chave
        }.ToString());
    }

    public async Task<List<Fato>> Listar(Guid id, CancellationToken ct)
    {
        await using var cmd = fonte.CreateCommand("""
            SELECT versao, operacao, tipo, formato, dados::text
            FROM eventos WHERE sessao = $1 ORDER BY versao
            """);
        cmd.Parameters.AddWithValue(id);
        await using var r = await cmd.ExecuteReaderAsync(ct);
        var fatos = new List<Fato>();
        while (await r.ReadAsync(ct))
        {
            var linha = new Linha(r.GetInt32(0), r.GetGuid(1), r.GetString(2),
                r.GetInt32(3), r.GetString(4));
            fatos.Add(linha.Ler());
        }
        return fatos;
    }

    public async Task Adicionar(Guid id, Fato f, CancellationToken ct)
    {
        var linha = Linha.Gravar(f);
        await using var cmd = fonte.CreateCommand("""
            INSERT INTO eventos(sessao, versao, operacao, tipo, formato, dados)
            VALUES ($1, $2, $3, $4, $5, $6::jsonb)
            """);
        cmd.Parameters.AddWithValue(id);
        cmd.Parameters.AddWithValue(linha.Versao);
        cmd.Parameters.AddWithValue(linha.Operacao);
        cmd.Parameters.AddWithValue(linha.Tipo);
        cmd.Parameters.AddWithValue(linha.Formato);
        cmd.Parameters.AddWithValue(linha.Dados);
        await cmd.ExecuteNonQueryAsync(ct);
    }
}
```

A ordem dos parâmetros acompanha `$1`, `$2` e assim por diante. O [corpo JSON](https://www.npgsql.org/doc/types/json.html) entra como texto parametrizado e recebe a conversão para `jsonb` no servidor. Na volta, comparamos os fatos decodificados. Espaços e ordem das propriedades podem mudar. O `ORDER BY` organiza as linhas segundo o relógio da sessão.

**Em `src/Api/Bilheteria.cs`, substitua**

```csharp
public record Mapa(int Versao, int[] Livres);

public sealed class Bilheteria
{
    private readonly Dictionary<Guid, List<Fato>> salas = [];

    public Mapa Ver(Guid id)
    {
        lock (salas) return Consulta.Montar(salas.GetValueOrDefault(id) ?? []);
    }

    public Recibo? Executar(Guid id, Pedido pedido)
    {
        lock (salas)
        {
            if (!salas.TryGetValue(id, out var sala)) salas[id] = sala = [];
            var fato = Escrita.Repor(sala).Decidir(pedido);
            if (fato is null) return null;
            sala.Add(fato);
            return fato.Recibo;
        }
    }
}
```

**Por**

```csharp
public record Mapa(int Versao, int[] Livres);

public sealed class Bilheteria(Banco banco)
{
    public async Task<Mapa> Ver(Guid id, CancellationToken ct)
    {
        var fatos = await banco.Listar(id, ct);
        Escrita.Repor(fatos);
        return Consulta.Montar(fatos);
    }

    public async Task<Recibo?> Executar(Guid id, Pedido pedido, CancellationToken ct)
    {
        var fatos = await banco.Listar(id, ct);
        var fato = Escrita.Repor(fatos).Decidir(pedido);
        if (fato is null) return null;
        await banco.Adicionar(id, fato, ct);
        return fato.Recibo;
    }
}
```

Em `Ver`, leia uma vez e examine a mesma lista de duas maneiras. Primeiro, `Escrita.Repor` confere quem pode liberar cada lugar. Depois, `Consulta.Montar` calcula a disponibilidade. Se a cadeira estiver ocupada e a liberação apontar para outra compra, olhar apenas o conjunto de livres faria uma venda indevida parecer possível.

**Em `src/Api/Program.cs`, substitua**

```csharp
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton<Bilheteria>();
var app = builder.Build();

app.MapGet("/sessoes/{id:guid}", (Guid id, Bilheteria loja) => loja.Ver(id));
app.MapPost("/sessoes/{id:guid}/comandos", (Guid id, Pedido pedido, Bilheteria loja) =>
{
    if (id == Guid.Empty || !pedido.Valido) return Results.BadRequest();
    var recibo = loja.Executar(id, pedido);
    return recibo is null ? Results.Conflict() : Results.Ok(recibo);
});
```

**Por**

```csharp
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton(_ => Banco.Abrir(builder.Configuration["Dados"] ?? "ingressos"));
builder.Services.AddSingleton<Banco>();
builder.Services.AddSingleton<Bilheteria>();
var app = builder.Build();

app.MapGet("/sessoes/{id:guid}", (Guid id, Bilheteria loja, CancellationToken ct) => loja.Ver(id, ct));
app.MapPost("/sessoes/{id:guid}/comandos",
    async (Guid id, Pedido pedido, Bilheteria loja, CancellationToken ct) =>
{
    if (id == Guid.Empty || !pedido.Valido) return Results.BadRequest();
    var recibo = await loja.Executar(id, pedido, ct);
    return recibo is null ? Results.Conflict() : Results.Ok(recibo);
});
```

`Executar` faz uma leitura e depois uma inserção. Há tempo para outra venda entre esses comandos. Por enquanto uma colisão no banco pode escapar como exceção. Antes de tratar esse caso vamos verificar a durabilidade e o isolamento das provas.

**Em `tests/Checks/BilheteriaTests.cs`, substitua**

```csharp
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

public class BilheteriaTests
```

**Por**

```csharp
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Hosting;
using Xunit;

public class Ensaio : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
        => builder.UseSetting("Dados", "provas");
}

public class BilheteriaTests
```

**Em `tests/Checks/BilheteriaTests.cs`, substitua**

```csharp
    public async Task Estreia()
    {
        await using var app = new WebApplicationFactory<Program>();
        var ct = TestContext.Current.CancellationToken;
        using var http = app.CreateClient();
```

**Por**

```csharp
    public async Task Estreia()
    {
        await using var app = new Ensaio();
        var ct = TestContext.Current.CancellationToken;
        using var http = app.CreateClient();
```

**Em `tests/Checks/BilheteriaTests.cs`, substitua**

```csharp
    public async Task ForaDaSala(int lugar, int esperada)
    {
        await using var app = new WebApplicationFactory<Program>();
        var ct = TestContext.Current.CancellationToken;
        using var http = app.CreateClient();
```

**Por**

```csharp
    public async Task ForaDaSala(int lugar, int esperada)
    {
        await using var app = new Ensaio();
        var ct = TestContext.Current.CancellationToken;
        using var http = app.CreateClient();
```

**Em `tests/Checks/ModelosTests.cs`, substitua**

```csharp
{
    [Fact]
    public void MapaIndependente()
    {
        var loja = new Bilheteria();
        var id = Guid.NewGuid();
        var antes = loja.Ver(id);
        Assert.NotNull(loja.Executar(id, new(Guid.NewGuid(), 3, 0)));
        Assert.Contains(3, antes.Livres);
        Assert.DoesNotContain(3, loja.Ver(id).Livres);
        Assert.Contains(3, loja.Ver(Guid.NewGuid()).Livres);
    }

    [Fact]
    public void OutraPoltrona()
    {
        var loja = new Bilheteria();
        var id = Guid.NewGuid();
        loja.Executar(id, new(Guid.NewGuid(), 3, 0));
        Assert.Null(loja.Executar(id, new(Guid.NewGuid(), 2, 0)));
        Assert.Equal(1, loja.Ver(id).Versao);
    }

    [Fact]
    public void OperacaoUnica()
    {
        var loja = new Bilheteria();
        var id = Guid.NewGuid();
        var op = Guid.NewGuid();
        loja.Executar(id, new(op, 3, 0));
        Assert.Null(loja.Executar(id, new(op, 2, 1)));
    }
}
```

**Por**

```csharp
{
    [Fact]
    public async Task MapaIndependente()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var fonte = Banco.Abrir("provas");
        var loja = new Bilheteria(new Banco(fonte));
        var id = Guid.NewGuid();
        var antes = (await loja.Ver(id, ct));
        Assert.NotNull(await loja.Executar(id, new(Guid.NewGuid(), 3, 0), ct));
        Assert.Contains(3, antes.Livres);
        Assert.DoesNotContain(3, (await loja.Ver(id, ct)).Livres);
        Assert.Contains(3, (await loja.Ver(Guid.NewGuid(), ct)).Livres);
    }

    [Fact]
    public async Task OutraPoltrona()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var fonte = Banco.Abrir("provas");
        var loja = new Bilheteria(new Banco(fonte));
        var id = Guid.NewGuid();
        await loja.Executar(id, new(Guid.NewGuid(), 3, 0), ct);
        Assert.Null(await loja.Executar(id, new(Guid.NewGuid(), 2, 0), ct));
        Assert.Equal(1, (await loja.Ver(id, ct)).Versao);
    }

    [Fact]
    public async Task OperacaoUnica()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var fonte = Banco.Abrir("provas");
        var loja = new Bilheteria(new Banco(fonte));
        var id = Guid.NewGuid();
        var op = Guid.NewGuid();
        await loja.Executar(id, new(op, 3, 0), ct);
        Assert.Null(await loja.Executar(id, new(op, 2, 1), ct));
    }
}
```

**Arquivo `tests/Checks/BancoTests.cs`**

```csharp
using Npgsql;
using Xunit;

public class BancoTests
{
    [Fact]
    public async Task Reabrir()
    {
        var ct = TestContext.Current.CancellationToken;
        var id = Guid.NewGuid();
        var um = new Fato(1, Guid.NewGuid(), 3, null);
        var dois = new Fato(2, Guid.NewGuid(), 3, um.Operacao);
        await using (var fonte = Banco.Abrir("provas"))
        {
            var banco = new Banco(fonte);
            await banco.Adicionar(id, um, ct);
            await banco.Adicionar(id, dois, ct);
        }
        await using var outra = Banco.Abrir("provas");
        var fatos = await new Banco(outra).Listar(id, ct);
        Assert.Equal([um, dois], fatos);
    }

    [Fact]
    public async Task SemTruncate()
    {
        await using var fonte = Banco.Abrir("provas");
        await using var cmd = fonte.CreateCommand("SELECT has_table_privilege('eventos','TRUNCATE')");
        Assert.Equal(false, await cmd.ExecuteScalarAsync(TestContext.Current.CancellationToken));
    }

    [Theory]
    [InlineData("UPDATE eventos SET tipo = 'x' WHERE false")]
    [InlineData("DELETE FROM eventos WHERE false")]
    public async Task Permissoes(string sql)
    {
        var ct = TestContext.Current.CancellationToken;
        await using var fonte = Banco.Abrir("provas");
        await using var conexao = await fonte.OpenConnectionAsync(ct);
        await using var tx = await conexao.BeginTransactionAsync(ct);
        await using var cmd = new NpgsqlCommand(sql, conexao, tx);
        var erro = await Assert.ThrowsAsync<PostgresException>(() => cmd.ExecuteNonQueryAsync(ct));
        Assert.Equal("42501", erro.SqlState);
    }
}
```

```bash
# Máquina
./m build -warnaserror
./m only BancoTests
./m test
docker compose exec -T db psql -U aluno -d ingressos -Atc 'SELECT count(*) FROM eventos'
```

São 22 testes. Na primeira passagem, antes de usar a API manualmente, a última resposta deve ser zero. Se já fez vendas na bancada, compare a contagem antes e depois da suíte. O teste de reabertura descarta a primeira fonte e recupera reserva e liberação por outra conexão. O código SQLSTATE `42501` confirma a recusa por permissão. Os comandos de prova usam filtros que não selecionam linhas.

**Experimente.** Acrescente `DESC` depois de `ORDER BY versao`. Mesmo com ambas as linhas intactas, `Reabrir` agora recebe a liberação primeiro. Volte à ordem crescente. A próxima ameaça ao histórico vem de dois guichês que leram exatamente a mesma versão.

**A seguir** · [6. A única posição que sobrou](06%20-%20A%20%C3%BAnica%20posi%C3%A7%C3%A3o%20que%20sobrou.md)
