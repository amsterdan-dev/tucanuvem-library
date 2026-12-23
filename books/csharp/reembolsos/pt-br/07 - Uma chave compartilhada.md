# 7. Uma chave compartilhada

Paulo coloca os relatórios do capítulo anterior na mesa. Os dois dizem “Registrado”. Desenha uma linha ao redor de cada execução. Em qual dos círculos vive a informação que os dois precisam consultar?

Ponha um terceiro retângulo fora deles. Ele vai guardar a despesa aprovada e, quando existir, o pagamento. API e lote podem encerrar sem apagar esse retângulo.

![API e lote têm objetos Banco separados que abrem o mesmo arquivo no volume.](imagens/processos.png)

## Dê ao banco a última palavra sobre a chave

Vamos usar SQLite pela biblioteca `Microsoft.Data.Sqlite`. Ela permite observar a instrução que ganha a disputa e testar duas conexões no mesmo arquivo. A aplicação usa chamadas síncronas, de acordo com as [limitações assíncronas desse provedor](https://learn.microsoft.com/en-us/dotnet/standard/data/sqlite/async). Isso ocupa a thread durante a operação e precisa ser reavaliado sob carga.

**Em `src/Infra/Infra.csproj`, substitua**

```xml
  <ItemGroup>
    <ProjectReference Include="../Aplicacao/Aplicacao.csproj" />
  </ItemGroup>
</Project>
```

**Por**

```xml
  <ItemGroup>
    <ProjectReference Include="../Aplicacao/Aplicacao.csproj" />
    <PackageReference Include="Microsoft.Data.Sqlite" Version="10.0.16" />
  </ItemGroup>
</Project>
```

**Arquivo `src/Infra/Banco.cs`**

```csharp
using Microsoft.Data.Sqlite;

namespace Infra;

public sealed class Banco
{
    private readonly string conexao;

    public Banco(string? arquivo)
    {
        conexao = new SqliteConnectionStringBuilder
        {
            DataSource = arquivo ?? Path.Combine(Path.GetTempPath(), "reembolsos.db"),
            Pooling = false,
            ForeignKeys = true
        }.ToString();
    }

    public SqliteConnection Abrir()
    {
        var db = new SqliteConnection(conexao);
        db.Open();
        return db;
    }

    public Banco Preparar()
    {
        using var db = Abrir();
        using var cmd = db.CreateCommand();
        cmd.CommandText = """
            CREATE TABLE IF NOT EXISTS despesas (
                codigo INTEGER PRIMARY KEY, titular TEXT NOT NULL,
                centavos INTEGER NOT NULL CHECK(centavos > 0)
            );
            CREATE TABLE IF NOT EXISTS pagamentos (
                codigo INTEGER PRIMARY KEY REFERENCES despesas(codigo),
                centavos INTEGER NOT NULL CHECK(centavos > 0)
            );
            INSERT INTO despesas VALUES (41,'lia',4280),(42,'rui',15500),(43,'lia',870)
            ON CONFLICT(codigo) DO NOTHING;
            """;
        cmd.ExecuteNonQuery();
        return this;
    }
}
```

O cadastro inicial é fictício e imutável no piloto. Ao iniciar de novo, o conflito na carga dos três exemplos preserva o que já existe. `CREATE TABLE IF NOT EXISTS` cria tabelas ausentes. Se mudar a estrutura de uma tabela que já existe, planeje a migração antes de reutilizar o arquivo.

`pagamentos.codigo` é ao mesmo tempo referência à despesa e chave primária. Se dividíssemos um reembolso em parcelas, a chave precisaria mudar. O código da despesa identifica a operação inteira neste acordo.

**Arquivo `src/Infra/Registro.cs`**

```csharp
using Aplicacao.Solicitacoes;
using Dominio;

namespace Infra;

public sealed class Registro(Banco banco) : IRegistro
{
    public Despesa? Obter(int codigo)
    {
        using var db = banco.Abrir();
        using var cmd = db.CreateCommand();
        cmd.CommandText = """
            SELECT d.titular, d.centavos, p.codigo IS NOT NULL
            FROM despesas d LEFT JOIN pagamentos p ON p.codigo=d.codigo
            WHERE d.codigo=$id
            """;
        cmd.Parameters.AddWithValue("$id", codigo);
        using var leitor = cmd.ExecuteReader();
        return leitor.Read()
            ? new Despesa(codigo, leitor.GetString(0), leitor.GetInt32(1), leitor.GetBoolean(2))
            : null;
    }

    public bool TentarGravar(Lancamento item)
    {
        using var db = banco.Abrir();
        using var cmd = db.CreateCommand();
        cmd.CommandText = """
            INSERT INTO pagamentos(codigo, centavos) VALUES ($id, $valor)
            ON CONFLICT(codigo) DO NOTHING
            """;
        cmd.Parameters.AddWithValue("$id", item.Codigo);
        cmd.Parameters.AddWithValue("$valor", item.Centavos);
        return cmd.ExecuteNonQuery() == 1;
    }
}
```

A junção à esquerda permite distinguir uma despesa em aberto de uma inexistente. O valor vem do cadastro. Os [parâmetros](https://learn.microsoft.com/en-us/dotnet/standard/data/sqlite/parameters) separam valores e instruções. Na escrita, [ON CONFLICT](https://www.sqlite.org/lang_upsert.html) trata a colisão da chave. Uma linha inserida confirma o sucesso. Neste esquema, ainda sem gatilhos, zero linhas indica que outro lançamento já ocupa a chave. Continuamos deixando outras falhas chegarem ao chamador.

## Aponte os dois programas para o mesmo arquivo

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
      ArquivoReembolsos: /state/student/reembolsos.db
    volumes:
      - .:/work
```

**Em `src/Api/Program.cs`, substitua**

```csharp

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton<IRegistro, Memoria>();
builder.Services.AddScoped<Solicitar>();
var app = builder.Build();

app.MapPost("/despesas/{codigo:int}/reembolsos", (int codigo, HttpRequest req, Solicitar caso) =>
```

**Por**

```csharp

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton(sp =>
    new Banco(sp.GetRequiredService<IConfiguration>()["ArquivoReembolsos"]).Preparar());
builder.Services.AddScoped<IRegistro, Registro>();
builder.Services.AddScoped<Solicitar>();
var app = builder.Build();
app.Services.GetRequiredService<Banco>();

app.MapPost("/despesas/{codigo:int}/reembolsos", (int codigo, HttpRequest req, Solicitar caso) =>
```

**Em `src/Lote/Entrada.cs`, substitua**

```csharp
{
    public static int Main(string[] args) =>
        Rodar(args, () => new Memoria(), Console.Out);

    public static int Rodar(string[] args, Func<IRegistro> criar, TextWriter saida)
```

**Por**

```csharp
{
    public static int Main(string[] args) =>
        Rodar(args, () => new Registro(
            new Banco(Environment.GetEnvironmentVariable("ArquivoReembolsos")).Preparar()), Console.Out);

    public static int Rodar(string[] args, Func<IRegistro> criar, TextWriter saida)
```

A API resolve a configuração pelo contêiner de serviços. O programa de linha de comando consulta a variável de ambiente. Ambos recebem `/state/student/reembolsos.db`. Cada programa cria seu próprio objeto `Banco`. Os dois abrem o mesmo arquivo no volume. Copiar o caminho para dois contêineres com volumes diferentes daria a cada um um histórico particular. Cada operação abre e fecha sua própria conexão. A inicialização explícita cria o esquema antes de atender.

A partir de agora, proteja o arquivo de estudo. Cada servidor de teste apontará para um arquivo temporário exclusivo. A prova da integração vai usar o mesmo arquivo temporário nos dois canais de um cenário.

**Em `tests/Checks/Cenario.cs`, substitua**

```csharp
using Microsoft.AspNetCore.Mvc.Testing;

public sealed class Cenario : WebApplicationFactory<Program>
{
    public HttpClient Cliente(string pessoa = "lia")
    {
```

**Por**

```csharp
using Microsoft.AspNetCore.Hosting;
using Infra;
using Microsoft.AspNetCore.Mvc.Testing;

public sealed class Cenario : WebApplicationFactory<Program>
{
    public string Arquivo { get; } = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}.db");
    public Banco Banco => new Banco(Arquivo).Preparar();

    protected override void ConfigureWebHost(IWebHostBuilder builder) =>
        builder.UseSetting("ArquivoReembolsos", Arquivo);

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing) File.Delete(Arquivo);
    }

    public HttpClient Cliente(string pessoa = "lia")
    {
```

**Arquivo `tests/Checks/CanaisTests.cs`**

```csharp
using System.Net;
using Infra;
using Lote;
using Xunit;

public class CanaisTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task UmaVezNosDoisSentidos(bool lotePrimeiro)
    {
        using var host = new Cenario();
        using var http = host.Cliente();
        var caminho = Path.GetTempFileName();
        try
        {
            File.WriteAllText(caminho, """{"despesa":41}""");
            int Enviar() => Entrada.Rodar(["lia", caminho],
                () => new Registro(host.Banco), TextWriter.Null);

            if (lotePrimeiro) Assert.Equal(0, Enviar());
            using var r = await http.PostAsync("/despesas/41/reembolsos", null,
                TestContext.Current.CancellationToken);
            Assert.Equal(lotePrimeiro ? HttpStatusCode.Conflict : HttpStatusCode.OK, r.StatusCode);
            Assert.Equal(3, Enviar());
            using var db = host.Banco.Abrir();
            using var cmd = db.CreateCommand();
            cmd.CommandText = "SELECT SUM(centavos) FROM pagamentos";
            Assert.Equal(4280L, cmd.ExecuteScalar());
        }
        finally { File.Delete(caminho); }
    }

    [Fact]
    public void LeituraAntigaNaoDuplica()
    {
        using var host = new Cenario();
        var a = new Registro(host.Banco);
        var b = new Registro(host.Banco);
        var x = a.Obter(43)!.Reembolsar()!;
        var y = b.Obter(43)!.Reembolsar()!;
        Assert.True(a.TentarGravar(x));
        Assert.False(b.TentarGravar(y));
        Assert.True(new Registro(host.Banco).Obter(43)!.Reembolsada);
    }
}
```

```bash
# Máquina
./m up
./m only CanaisTests
./m test
```

A primeira linha aplica a nova variável ao container. Confira três casos novos e 40 ao todo. Leia `UmaVezNosDoisSentidos` duas vezes. Comece pelo lote. Depois deixe o HTTP vencer. A consulta à soma encontra 4.280 centavos nos dois percursos. Há dois adaptadores reais no processo de teste. Ainda precisamos confrontar os executáveis em processos distintos.

## Compare os dois relatórios do turno

Em um volume novo, execute o comando abaixo duas vezes. Guarde as cinco linhas e a saída de cada rodada. Que medida separa o resultado de hoje daquele que vimos no capítulo anterior?

```bash
# Máquina
./m lote lia "amostras/turno A.jsonl"
echo $?
```

**Confira.** Na primeira rodada, as linhas 1 e 5 registram a 41 e a 43. Na segunda, ambas dizem `Repetido`. As linhas 2, 3 e 4 continuam iguais. A saída continua sendo 3 nas duas rodadas. No capítulo anterior, a linha 1 voltava a dizer `Registrado`. Se o seu primeiro relatório já indicou repetições, investigue o volume que montou antes de mudar a regra. Guarde esse banco para as próximas aulas.

## Exercício · Um sucesso falso

Troque `cmd.ExecuteNonQuery() == 1` por `cmd.ExecuteNonQuery() >= 0` em `Registro` e rode a classe. Qual verificação ainda passaria se olhássemos apenas o dinheiro?

**Resposta comentada.** A chave do banco preserva um único pagamento. As duas leituras antigas, porém, anunciam sucesso. `LeituraAntigaNaoDuplica` exige que a segunda perca. Restaure a comparação. O próximo pedido de Paulo depende de saber quem realmente ganhou.

**A seguir** · [8. Quem carimbou a ficha](08%20-%20Quem%20carimbou%20a%20ficha.md)
