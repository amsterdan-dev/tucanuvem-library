# 4. O que o banco realmente leu

Bia recebe o primeiro palpite. “A segunda loja deve estar com muitos produtos. Crie um índice.” Antes de alterar o esquema, descubra quantas linhas a consulta realmente visita.

## Dê peso à consulta

Crie um conjunto fixo de dez mil produtos por loja, com descrição suficientemente longa para tornar o custo de transferir colunas visível. A chave primária ordena primeiro por loja e depois por código. A busca precisa das primeiras cinco linhas de uma loja. Dentro desse recorte, a ordem do índice pode atender à ordenação pedida.

**Arquivo `db/inicio.sql`**

```sql
CREATE TABLE produto(
    loja int NOT NULL,
    codigo int NOT NULL,
    centavos int NOT NULL CHECK (centavos > 0),
    descricao text NOT NULL,
    PRIMARY KEY (loja, codigo)
);
INSERT INTO produto
SELECT l, i, l * 1000 + i, repeat('camisa ', 20)
FROM generate_series(1, 2) l CROSS JOIN generate_series(1, 10000) i;
ANALYZE produto;
CREATE DATABASE provas TEMPLATE vitrine;
```

O script prepara também `provas`, uma cópia inicial para testes. O PostgreSQL executa os scripts de inicialização ao criar o diretório de dados. Editar esse arquivo depois de o volume existir não altera o esquema em uso. Veremos uma migração explícita no capítulo 12.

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
      Dados: vitrine
    depends_on:
      db:
        condition: service_healthy
    volumes:
      - .:/work
```

**Em `compose.yaml`, substitua**

```yaml
    ports:
      - "127.0.0.1:${VITRINE_PORT:-5590}:5590"
volumes:
  perfil:
```

**Por**

```yaml
    ports:
      - "127.0.0.1:${VITRINE_PORT:-5590}:5590"
  db:
    image: postgres:18.7-alpine
    environment:
      POSTGRES_USER: aluno
      POSTGRES_DB: vitrine
      POSTGRES_PASSWORD: ${BANCO_CHAVE:-}
    volumes:
      - dados:/var/lib/postgresql
      - ./db/inicio.sql:/docker-entrypoint-initdb.d/01.sql:ro
    healthcheck:
      test: ["CMD", "pg_isready", "-h", "127.0.0.1", "-U", "aluno", "-d", "vitrine"]
      interval: 2s
      timeout: 4s
      retries: 40
volumes:
  dados:
  perfil:
```

O nome `db` funciona dentro da rede Docker. O banco fica sem porta publicada. A verificação de saúde usa TCP para aguardar o serviço. Guarde o arquivo `.env` que criamos no início. Vamos acrescentar uma senha aleatória de laboratório sem exibi-la.

```bash
# Máquina
if ! grep -q '^BANCO_CHAVE=.' .env; then
    chave=$(docker run --rm --network none mcr.microsoft.com/dotnet/sdk:10.0.405 cat /proc/sys/kernel/random/uuid)
    printf 'BANCO_CHAVE=%s\n' "$chave" >> .env
fi
docker compose up -d --build --wait
```

A imagem do SDK lê um UUID do Linux em um contêiner efêmero sem rede. Mantenha a chave enquanto usar o volume. Alterá-la no arquivo não troca a senha já gravada no PostgreSQL. Incorpore o preparo ao `up`.

**Em `m`, substitua**

```bash
        if [ ! -f .env ]; then
            (set -C; printf 'DEV_UID=%s\nDEV_GID=%s\n' "$(id -u)" "$(id -g)" > .env)
        fi
        docker compose up -d --build --wait ;;
```

**Por**

```bash
        if [ ! -f .env ]; then
            (set -C; printf 'DEV_UID=%s\nDEV_GID=%s\n' "$(id -u)" "$(id -g)" > .env)
        fi
        if ! grep -q '^BANCO_CHAVE=.' .env; then
            chave=$(docker run --rm --network none mcr.microsoft.com/dotnet/sdk:10.0.405 cat /proc/sys/kernel/random/uuid)
            printf 'BANCO_CHAVE=%s\n' "$chave" >> .env
        fi
        docker compose up -d --build --wait ;;
```

## Retire a conexão do caminho assim que puder

Adicione o [Npgsql](https://www.npgsql.org/doc/basic-usage.html). Um `NpgsqlDataSource` duradouro mantém um pool de conexões. Cada busca toma uma delas por empréstimo. Os escopos `await using` devolvem os recursos mesmo se a leitura falhar. A consulta envia o número da loja como parâmetro e traz só código e preço.

**Em `src/Api/Api.csproj`, substitua**

```xml
    <PackageReference Include="OpenTelemetry.Exporter.Console" Version="1.22.0" />
    <PackageReference Include="OpenTelemetry.Instrumentation.AspNetCore" Version="1.21.0" />
  </ItemGroup>
</Project>
```

**Por**

```xml
    <PackageReference Include="OpenTelemetry.Exporter.Console" Version="1.22.0" />
    <PackageReference Include="OpenTelemetry.Instrumentation.AspNetCore" Version="1.21.0" />
    <PackageReference Include="Npgsql" Version="10.0.4" />
  </ItemGroup>
</Project>
```

**Arquivo `src/Api/Catalogo.cs`**

```csharp
using Npgsql;

public sealed class Catalogo(NpgsqlDataSource fonte) : IBusca
{
    public static NpgsqlDataSource Abrir(string banco, int limite = 8) =>
        NpgsqlDataSource.Create(new NpgsqlConnectionStringBuilder
        {
            Host = "db", Username = "aluno", Database = banco, MaxPoolSize = limite,
            Password = Environment.GetEnvironmentVariable("BANCO_CHAVE"),
            Timeout = 4, CommandTimeout = 3
        }.ConnectionString);

    public async Task<Item[]> Ler(int loja, CancellationToken ct)
    {
        await using var conexao = await fonte.OpenConnectionAsync(ct);
        await using var cmd = conexao.CreateCommand();
        cmd.CommandText = """
            SELECT codigo, centavos FROM produto
            WHERE loja = $1 ORDER BY codigo LIMIT 5
            """;
        cmd.Parameters.AddWithValue(loja);
        await using var linhas = await cmd.ExecuteReaderAsync(ct);
        var itens = new List<Item>(5);
        while (await linhas.ReadAsync(ct))
            itens.Add(new Item(linhas.GetInt32(0), linhas.GetInt32(1)));
        return itens.ToArray();
    }
}
```

Se `Dados` estiver definido, a aplicação usará o banco indicado. Nos testes HTTP, selecione explicitamente `provas`. A amostra inicial continua útil para conferir o resultado dos primeiros cinco itens.

**Em `src/Api/Program.cs`, substitua**

```csharp
        .WithMetrics(m => m.AddMeter("Vitrine").AddConsoleExporter());
}
builder.Services.AddSingleton<IBusca, Amostra>();
var app = builder.Build();

```

**Por**

```csharp
        .WithMetrics(m => m.AddMeter("Vitrine").AddConsoleExporter());
}
if (builder.Configuration["Dados"] is { Length: > 0 } banco)
{
    builder.Services.AddSingleton(_ => Catalogo.Abrir(banco));
    builder.Services.AddSingleton<IBusca, Catalogo>();
}
else builder.Services.AddSingleton<IBusca, Amostra>();
var app = builder.Build();

```

**Em `tests/Checks/BuscaTests.cs`, substitua**

```csharp
    public async Task CincoNaOrdem(int loja, int primeiro)
    {
        using var servidor = new WebApplicationFactory<Program>();
        using var http = servidor.CreateClient();
        var itens = await http.GetFromJsonAsync<Item[]>($"/busca/{loja}",
```

**Por**

```csharp
    public async Task CincoNaOrdem(int loja, int primeiro)
    {
        using var servidor = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(b => b.UseSetting("Dados", "provas"));
        using var http = servidor.CreateClient();
        var itens = await http.GetFromJsonAsync<Item[]>($"/busca/{loja}",
```

**Em `tests/Checks/BuscaTests.cs`, substitua**

```csharp
    public async Task RecusaLoja(int loja)
    {
        using var servidor = new WebApplicationFactory<Program>();
        using var http = servidor.CreateClient();
        using var resposta = await http.GetAsync($"/busca/{loja}", TestContext.Current.CancellationToken);
```

**Por**

```csharp
    public async Task RecusaLoja(int loja)
    {
        using var servidor = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(b => b.UseSetting("Dados", "provas"));
        using var http = servidor.CreateClient();
        using var resposta = await http.GetAsync($"/busca/{loja}", TestContext.Current.CancellationToken);
```

**Arquivo `tests/Checks/BancoTests.cs`**

```csharp
using Xunit;

public class BancoTests
{
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(9)]
    public async Task Recorte(int loja)
    {
        var ct = TestContext.Current.CancellationToken;
        await using var fonte = Catalogo.Abrir("provas");
        var itens = await new Catalogo(fonte).Ler(loja, ct);
        if (loja == 9) Assert.Empty(itens);
        else Assert.Equal(await new Amostra().Ler(loja, ct), itens);
    }

    [Fact]
    public async Task VolumeConhecido()
    {
        await using var fonte = Catalogo.Abrir("provas");
        await using var cmd = fonte.CreateCommand("SELECT count(*) FROM produto");
        Assert.Equal(20000L, await cmd.ExecuteScalarAsync(TestContext.Current.CancellationToken));
    }
}
```

## Leia o plano

```bash
# Máquina
./m up
./m only BancoTests
./m test
docker compose exec db psql -X -v ON_ERROR_STOP=1 -U aluno -d vitrine -c 'EXPLAIN (ANALYZE, BUFFERS) SELECT codigo, centavos FROM produto WHERE loja=2 ORDER BY codigo LIMIT 5'
```

Espere 18 testes. `-X` ignora preferências pessoais do cliente e `ON_ERROR_STOP` interrompe a execução em caso de erro. [EXPLAIN ANALYZE](https://www.postgresql.org/docs/current/using-explain.html) executa a consulta. Use-o com cuidado especial se o comando puder escrever dados.

Na bancada, `Index Scan using produto_pkey` entregou cinco linhas e `Limit` encerrou a leitura. `Buffers` distinguiu páginas já presentes no cache do PostgreSQL das que ele precisou ler. Uma leitura pode encontrar dados no cache do sistema operacional. Repita e compare os contadores. O tempo de execução do plano não inclui todo o caminho HTTP.

**Desafio.** Troque `LIMIT 5` por `LIMIT 4` só em `Catalogo.cs`. Execute a classe e restaure. Por que medir apenas a duração do SQL poderia premiar esse erro?

**Resposta comentada.** Há menos trabalho, mas falta um produto. `Recorte` compara a página inteira. Ainda não há evidência para duplicar o índice. Se o banco responde em uma fração de milissegundo e o usuário aguarda um segundo, o restante do caminho merece atenção.

**A seguir** · [5. Cinquenta clientes de laboratório](05%20-%20Cinquenta%20clientes%20de%20laborat%C3%B3rio.md)
