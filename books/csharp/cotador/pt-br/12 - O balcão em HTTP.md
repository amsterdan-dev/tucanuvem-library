# 12. O balcão em HTTP

A equipe do depósito quer integrar o visor. Joana explica o procedimento. O operador envia gramas e região, recebe um número para a cotação e volta a esse número para decidir. Recalcular o preço na hora da decisão poderia fazer alguém aceitar uma oferta diferente da que viu.

Antes de desenhar rotas, responda a uma pergunta de atendimento. Qual a diferença entre enviar zero grama e enviar trinta quilos para a serra? O primeiro pedido é inválido. O segundo descreve uma caixa válida, embora não haja transportadora disponível.

## Guarde o aprendizado do balcão

Antes de abrir a porta HTTP, registre a caixa de 567 g. Se você terminou o exercício anterior com essa linha no arquivo, apenas confira se ela aparece uma vez.

**Em `tests/Checks/ExtensionTests.cs`, substitua**

```csharp
    [InlineData(453, 16)]
    [InlineData(454, 17)]
    [InlineData(10001, 353)]
    public void EnviaOncasIniciadas(int grams, int expected)
```

**Por**

```csharp
    [InlineData(453, 16)]
    [InlineData(454, 17)]
    [InlineData(567, 21)]
    [InlineData(10001, 353)]
    public void EnviaOncasIniciadas(int grams, int expected)
```

```bash
# Máquina
./m only ExtensionTests
```

Agora são doze casos nessa classe. Uma aproximação de duas casas na unidade já não consegue passar despercebida.

## Monte a aplicação

O projeto Web depende da biblioteca. A suíte de testes ganha uma referência ao projeto Web e uma fábrica para iniciar a aplicação em memória. A solução na raiz ajuda a localizar o diretório da aplicação.

**Arquivo `src/Desk/Desk.csproj`**

```xml
<Project Sdk="Microsoft.NET.Sdk.Web">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>
  <ItemGroup>
    <ProjectReference Include="../Freight/Freight.csproj" />
  </ItemGroup>
</Project>
```

**Em `Cotador.slnx`, substitua**

```xml
  <Project Path="src/Freight/Freight.csproj" />
  <Project Path="tests/Checks/Checks.csproj" />
</Solution>
```

**Por**

```xml
  <Project Path="src/Freight/Freight.csproj" />
  <Project Path="tests/Checks/Checks.csproj" />
  <Project Path="src/Desk/Desk.csproj" />
</Solution>
```

**Em `tests/Checks/Checks.csproj`, substitua**

```xml
    <ProjectReference Include="../../src/Freight/Freight.csproj" />
    <PackageReference Include="xunit.v3" Version="4.0.4" />
  </ItemGroup>
</Project>
```

**Por**

```xml
    <ProjectReference Include="../../src/Freight/Freight.csproj" />
    <PackageReference Include="xunit.v3" Version="4.0.4" />
    <PackageReference Include="Microsoft.AspNetCore.Mvc.Testing" Version="10.0.16" />
    <ProjectReference Include="../../src/Desk/Desk.csproj" />
  </ItemGroup>
</Project>
```

O visor precisa reconhecer uma decisão incompatível. Dê a esse conflito um tipo próprio e ajuste o teste que antes observava a exceção geral. A transição e o preço continuam os mesmos. Capturar toda `InvalidOperationException` na API poderia atribuir ao cliente um erro na configuração do servidor.

**Em `src/Freight/Quote.cs`, substitua**

```csharp
namespace Freight;

public enum Status { Pending, Accepted, Declined }
```

**Por**

```csharp
namespace Freight;

public sealed class DecisionConflict(string message) : InvalidOperationException(message);

public enum Status { Pending, Accepted, Declined }
```

**Em `src/Freight/Quote.cs`, substitua**

```csharp
    private abstract class Phase
    {
        public virtual Status Accept() => throw new InvalidOperationException("Já recusada.");
        public virtual Status Decline() => throw new InvalidOperationException("Já aceita.");
    }

```

**Por**

```csharp
    private abstract class Phase
    {
        public virtual Status Accept() => throw new DecisionConflict("Já recusada.");
        public virtual Status Decline() => throw new DecisionConflict("Já aceita.");
    }

```

**Em `tests/Checks/StateTests.cs`, substitua**

```csharp
        Assert.True(decide());
        Assert.False(decide());
        Assert.Throws<InvalidOperationException>(() => reverse());
        Assert.Equal(expected, quote.Status);
        Assert.Equal(1321, quote.Cents);
```

**Por**

```csharp
        Assert.True(decide());
        Assert.False(decide());
        Assert.Throws<DecisionConflict>(() => reverse());
        Assert.Equal(expected, quote.Status);
        Assert.Equal(1321, quote.Cents);
```

## Escolha quem vive por requisição

O plano de atendimento guarda apenas objetos sem estado mutável por requisição. Podemos compartilhar essa montagem. O contexto, o repositório e a operação de decisão pertencem à requisição. Ao adicionar pelo repositório e confirmar no contexto recebido pela rota, dependemos de ambos receberem a mesma instância de `Ledger`.

**Arquivo `src/Desk/Program.cs`**

```csharp
using Freight;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddDbContext<Ledger>((services, options) =>
{
    var config = services.GetRequiredService<IConfiguration>();
    var file = config["LedgerPath"] ?? Path.Combine(Path.GetTempPath(), "cotador.db");
    var connection = new SqliteConnectionStringBuilder { DataSource = file, Pooling = false };
    options.UseSqlite(connection.ToString());
});
builder.Services.AddScoped<IQuotes, Quotes>();
builder.Services.AddScoped<Booking>();
builder.Services.AddSingleton(Freight.Route.Extended());
var app = builder.Build();
using (var scope = app.Services.CreateScope())
    scope.ServiceProvider.GetRequiredService<Ledger>().Database.EnsureCreated();

app.MapGet("/pronto", () => new { service = "cotador" });
app.MapPost("/cotacoes", (Order order, Freight.Route plan, IQuotes store, Ledger db) =>
{
    Zone? zone = order.Zone switch
    {
        "cidade" => Zone.City,
        "serra" => Zone.Hills,
        _ => null
    };
    if (zone is null) return Results.BadRequest();
    Parcel parcel;
    try { parcel = new Parcel(order.Grams, zone.Value); }
    catch (ArgumentOutOfRangeException) { return Results.BadRequest(); }

    if (plan.Find(parcel) is not Offer offer) return Results.UnprocessableEntity();
    var quote = new Quote(offer);
    store.Add(quote);
    db.SaveChanges();
    return Results.Created($"/cotacoes/{quote.Id}", View(quote));
});
app.MapGet("/cotacoes/{id:guid}", (Guid id, Ledger db) =>
    db.Quotes.AsNoTracking().SingleOrDefault(q => q.Id == id) is Quote quote
        ? Results.Ok(View(quote)) : Results.NotFound());
app.MapPost("/cotacoes/{id:guid}/{action}", (Guid id, string action, Booking booking) =>
{
    if (action is not ("aceitar" or "recusar")) return Results.NotFound();
    try
    {
        var status = booking.Decide(id, action == "aceitar");
        return Results.Ok(new { status = status.ToString() });
    }
    catch (KeyNotFoundException) { return Results.NotFound(); }
    catch (DecisionConflict) { return Results.Conflict(); }
    catch (DbUpdateConcurrencyException) { return Results.Conflict(); }
});
app.Run();

static object View(Quote q) => new { q.Id, q.Carrier, q.Cents, status = q.Status.ToString() };
public record Order(int Grams, string? Zone);
public partial class Program;
```

A primeira rota de escrita usa `Route.Extended`, persiste o preço aceito pelo parceiro e devolve 201 com `Location`. A consulta usa o contexto diretamente. A ação seguinte delega a `Booking`. Um conflito observado no objeto e uma atualização concorrente detectada pelo banco levam a 409. A integração externa continua simulada.

O arquivo SQLite da bancada ficará no volume de perfil. A imagem de ensaio usará o diretório temporário do container. Altere o Compose e recrie o serviço para que receba a nova variável. Uma alteração no Compose pede uma nova partida, mesmo que o código já esteja visível pelo volume.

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
      LedgerPath: /state/student/cotador.db
    volumes:
      - .:/work
```

```bash
# Máquina
./m up
```

## Acompanhe uma requisição de verdade dentro do teste

A [fábrica de integração do ASP.NET Core](https://learn.microsoft.com/en-us/aspnet/core/test/integration-tests?view=aspnetcore-10.0) substitui o caminho do banco para cada teste. O contexto busca o caminho ao ser configurado. O teste limpa apenas o próprio arquivo ao encerrar. `Pooling = false` facilita liberar o arquivo nessa bancada. A suíte atravessa rotas e serialização com transporte em memória.

**Arquivo `tests/Checks/ApiTests.cs`**

```csharp
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Freight;
using Xunit;

public class ApiTests
{
    private sealed class Host : WebApplicationFactory<Program>
    {
        private readonly string path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}.db");
        protected override void ConfigureWebHost(IWebHostBuilder builder) =>
            builder.UseSetting("LedgerPath", path);

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (disposing) File.Delete(path);
        }
    }

    [Theory]
    [InlineData(0, "cidade", 400)]
    [InlineData(800, "fora", 400)]
    [InlineData(19845, "serra", 422)]
    [InlineData(30000, "serra", 422)]
    public async Task ExplicaRecusa(int grams, string zone, int expected)
    {
        using var host = new Host();
        using var client = host.CreateClient();
        using var reply = await client.PostAsJsonAsync("/cotacoes", new { grams, zone },
            TestContext.Current.CancellationToken);
        Assert.Equal(expected, (int)reply.StatusCode);
        using var scope = host.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<Ledger>();
        Assert.Empty(db.Quotes.ToList());
        Assert.Empty(db.Dispatches.ToList());
    }

    [Theory]
    [InlineData(10000, "cidade", "norte", 9420)]
    [InlineData(10001, "cidade", "sul", 5850)]
    [InlineData(19844, "serra", "serra", 3900)]
    public async Task CaminhoDoPacote(int grams, string zone, string carrier, int cents)
    {
        using var host = new Host();
        using var client = host.CreateClient();
        var ct = TestContext.Current.CancellationToken;
        using var response = await client.PostAsJsonAsync("/cotacoes", new { grams, zone }, ct);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<JsonElement>(ct);
        var id = created.GetProperty("id").GetGuid();
        Assert.NotEqual(Guid.Empty, id);
        Assert.Equal($"/cotacoes/{id}", response.Headers.Location?.ToString());
        var stored = await client.GetFromJsonAsync<JsonElement>(response.Headers.Location, ct);
        foreach (var item in new[] { created, stored })
        {
            Assert.Equal(id, item.GetProperty("id").GetGuid());
            Assert.Equal(carrier, item.GetProperty("carrier").GetString());
            Assert.Equal(cents, item.GetProperty("cents").GetInt32());
            Assert.Equal("Pending", item.GetProperty("status").GetString());
        }
    }

    [Fact]
    public async Task DoPrecoAEntrega()
    {
        var ct = TestContext.Current.CancellationToken;
        using var host = new Host();
        using var client = host.CreateClient();
        var order = new { grams = 10001, zone = "serra" };
        using var created = await client.PostAsJsonAsync("/cotacoes", order, ct);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var path = created.Headers.Location!.ToString();
        var first = await client.GetFromJsonAsync<JsonElement>(path, ct);
        Assert.Equal(2859, first.GetProperty("cents").GetInt32());
        Assert.Equal("Pending", first.GetProperty("status").GetString());

        var id = first.GetProperty("id").GetGuid();
        using var typo = await client.PostAsync(path + "/acietar", null, ct);
        Assert.Equal(HttpStatusCode.NotFound, typo.StatusCode);
        var pending = await client.GetFromJsonAsync<JsonElement>(path, ct);
        Assert.Equal("Pending", pending.GetProperty("status").GetString());
        using (var scope = host.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<Ledger>();
            Assert.Empty(db.Dispatches.ToList());
        }

        int DispatchId()
        {
            using var scope = host.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<Ledger>();
            var dispatch = Assert.Single(db.Dispatches.ToList());
            Assert.Equal(id, dispatch.QuoteId);
            return dispatch.Id;
        }

        using var ok = await client.PostAsync(path + "/aceitar", null, ct);
        Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
        var dispatchId = DispatchId();
        using var again = await client.PostAsync(path + "/aceitar", null, ct);
        Assert.Equal(HttpStatusCode.OK, again.StatusCode);
        Assert.Equal(dispatchId, DispatchId());
        using var reverse = await client.PostAsync(path + "/recusar", null, ct);
        Assert.Equal(HttpStatusCode.Conflict, reverse.StatusCode);
        Assert.Equal(dispatchId, DispatchId());
        var last = await client.GetFromJsonAsync<JsonElement>(path, ct);
        Assert.Equal("Accepted", last.GetProperty("status").GetString());
        Assert.Equal(2859, last.GetProperty("cents").GetInt32());
    }
}
```

```bash
# Máquina
./m build -warnaserror
./m only ApiTests
./m test
```

Espere 72 casos. Compare primeiro duas caixas da cidade. Com 10.000 g, o Norte calcula 10.300 centavos. Retire dez por cento e some 150 para chegar a 9.420. Um grama a mais transfere o atendimento ao Sul. Os 101 blocos de 100 g custam 800 + 101 × 50, ou 5.850 centavos. O frete ficou mais barato porque mudou o contrato.

Na serra, 700 onças correspondem a 19.844,6661875 g. A caixa de 19.844 g cabe. A de 19.845 g precisaria da onça seguinte. Se o sistema aceitar a primeira com `201` mas devolver outro preço quando consultado, qual das duas respostas você usaria para autorizar o envio? Compare os dois recibos antes de aceitar a cotação.

O teste segue o endereço devolvido em `Location` em vez de montar uma chave esperada. Leia os resultados que interessam a Joana.

| Ação | Resultado combinado |
| --- | --- |
| Peso ou região inválidos | 400 |
| Caixa válida sem cobertura | 422 |
| Cotação criada | 201 e endereço para consulta |
| Digitação incorreta de `acietar` | 404, cotação ainda pendente e nenhum envio |
| Aceite e repetição após a primeira resposta | 200 em cada pedido |
| Tentativa de inverter a decisão | 409 |
| Consulta após a tentativa | 200, aceita e com o preço inicial |

Se dois atendentes lerem `Pending` antes da primeira gravação, o segundo pode receber 409 mesmo pedindo o mesmo aceite. É a leitura antiga de `DoisAceitesComALeituraAntiga` do capítulo 10. A API traduz `DbUpdateConcurrencyException` para o mesmo status do conflito de decisões. Antes de anunciar uma recusa, consulte o endereço da cotação e leia o estado gravado.

### O envio que o visor não mostra

Imagine que a API grave `Accepted` e se esqueça da coleta. A leitura do preço, os dois aceites e o conflito poderiam continuar corretos. Para observar a segunda obrigação, a fábrica abre um [novo contexto do EF Core](https://learn.microsoft.com/en-us/ef/core/change-tracking/) após cada resposta. Primeiro digitamos `acietar` de propósito. Sem a verificação do nome da ação, qualquer palavra diferente de `aceitar` poderia recusar a proposta. A cotação deve continuar pendente, sem envio. Após o aceite correto, a prova exige exatamente um envio ligado à cotação e guarda seu identificador. Tanto a repetição quanto o conflito devem preservar esse identificador. Apagar a coleta e criar outra com um número diferente conservaria a contagem e violaria o acordo.

Nas recusas iniciais o arquivo começa vazio. Confira que continua sem cotações e sem envios. A prova se apoia no banco exclusivo de cada caso. Em uma base compartilhada seria necessário identificar as linhas da operação. O cliente HTTP comum enxerga só o recibo. O acesso ao banco pertence ao teste e não exige criar uma rota administrativa.

## Saia do cliente em memória

```bash
# Máquina A
docker compose exec dev dotnet watch --project src/Desk run --no-launch-profile -- --urls http://0.0.0.0:5550
```

A opção `--no-launch-profile` evita sobrepor a configuração com perfis locais. Depois do separador `--` passamos a URL à aplicação. Mantenha esse terminal aberto. Use a mesma pasta e o mesmo nome de projeto no segundo.

```bash
# Máquina B
docker compose exec dev bash
```

```bash
# dev
set -o pipefail
base=http://localhost:5550
curl -fsS "$base/pronto" | jq .
reply=$(curl -fsS -H 'Content-Type: application/json' \
    -d '{"grams":10001,"zone":"serra"}' "$base/cotacoes")
echo "$reply" | jq .
id=$(echo "$reply" | jq -er .id)
curl -fsS -X POST "$base/cotacoes/$id/aceitar" | jq .
curl -fsS "$base/cotacoes/$id" | jq .
```

Em algumas execuções no Linux, `dotnet watch` registrou uma falha de leitura de `staticwebassets.development.json` e continuou iniciando a API. Aguarde a mensagem de escuta. O pedido a `/pronto` testa a inicialização. A troca de nome a seguir testa a recarga. Se a API parar ou o nome não mudar, examine o primeiro erro de compilação ou de inicialização no terminal A.

O terminal B está dentro de `dev` e sempre usa 5550. O cliente falha em erros HTTP com `-f` e silencia a barra de progresso com `-sS`, preservando os erros. O `jq -er` extrai o identificador sem aspas e sinaliza um valor ausente. Confira `serra`, 2.859 centavos e a passagem de `Pending` para `Accepted`. Cada novo POST de criação gera outra identidade.

## Exercício · O pedido repetido

Mantenha A em execução e use o mesmo shell em B. Repita o aceite e tente recusar a mesma cotação. Por que não basta repetir o POST de criação? Como ver o status de um conflito sem perder a resposta de erro?

**Resposta comentada.** A criação designa uma nova negociação. Repetir uma decisão exige usar a mesma chave. A opção `-i` mostra os cabeçalhos e o status. Aqui queremos ler também a resposta do conflito.

```bash
# dev, ainda em B
curl -i -X POST "$base/cotacoes/$id/aceitar"
curl -i -X POST "$base/cotacoes/$id/recusar"
curl -fsS "$base/cotacoes/$id" | jq .
```

Espere 200, depois 409 e, na consulta, `Accepted`. Só então digite `exit` em B. Se já tiver saído e perdido o identificador, reabra o shell e refaça a sequência desde `set -o pipefail`. Você criará outra cotação para o exercício.

## Confira a recarga

Na máquina, abra `http://localhost:5550/pronto`, usando a porta externa que escolheu. Altere temporariamente `"cotador"` para `"cotador-teste"` nessa resposta, aguarde a recarga e confira a mudança. Desfaça a edição e observe a resposta original. Encerre o servidor com Ctrl+C no terminal A.

**Em `m`, substitua**

```bash
        [ "$#" -eq 1 ] || { echo 'Informe uma classe de teste' >&2; exit 2; }
        dev dotnet test --project tests/Checks --filter-class "$1" --minimum-expected-tests 1 ;;
    sql) fixed "$@"; dev dotnet test --project tests/Checks --filter-class QueryTests --output Detailed --minimum-expected-tests 5 ;;
    help|-h|--help)
```

**Por**

```bash
        [ "$#" -eq 1 ] || { echo 'Informe uma classe de teste' >&2; exit 2; }
        dev dotnet test --project tests/Checks --filter-class "$1" --minimum-expected-tests 1 ;;
    watch) fixed "$@"; dev dotnet watch --project src/Desk run --no-launch-profile -- --urls http://0.0.0.0:5550 ;;
    sql) fixed "$@"; dev dotnet test --project tests/Checks --filter-class QueryTests --output Detailed --minimum-expected-tests 5 ;;
    help|-h|--help)
```

**Em `m`, substitua**

```bash
  only Classe         Executar uma classe e exigir pelo menos um teste
  sql                 Inspecionar o SQL das consultas comparadas
HELP
        ;;
```

**Por**

```bash
  only Classe         Executar uma classe e exigir pelo menos um teste
  sql                 Inspecionar o SQL das consultas comparadas
  watch               Rodar a API com recarga na porta interna 5550
HELP
        ;;
```

```bash
# Máquina
./m help
./m watch
```

Use o atalho na próxima partida. Pare com Ctrl+C antes de avançar. Ao investigar uma falha, comece pela primeira divergência. Se o preço já estiver errado no POST, reproduza a mesma caixa em `ExtensionTests`. Se o preço estiver certo e o GET falhar, investigue o caminho do arquivo e a confirmação da escrita.

**A seguir** · [A última caixa do dia](13%20-%20A%20%C3%BAltima%20caixa%20do%20dia.md)
