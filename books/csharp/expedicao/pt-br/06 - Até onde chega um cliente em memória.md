# 6. Até onde chega um cliente em memória

O aplicativo do balcão oferece duas ações. Para um pedido malformado, abre o formulário de correção. Quando uma remessa já tem etiqueta com outro peso, pede que Bia confira a caixa. Os dois casos terminam sem uma nova emissão.

Caio troca a resposta de conflito por uma resposta de pedido inválido. A suíte de 23 testes continua verde. **Qual parte da decisão de Bia ninguém testou ainda?**

## Faça o pedido passar pelo ASP.NET Core

Até aqui instanciamos classes diretamente. Uma chamada a `Desk.Send` não atravessa o roteamento, a leitura do JSON ou a formação da resposta. Vamos construir um cliente com [WebApplicationFactory e TestServer](https://learn.microsoft.com/en-us/aspnet/core/test/integration-tests?view=aspnetcore-10.0). A aplicação executa no processo de teste. O transporte em memória dispensa escolher uma porta.

Acrescente a solução na raiz. Ela registra os dois projetos e ajuda a localizar os fontes da aplicação ao determinar a raiz de conteúdo. A referência entre os projetos continua no arquivo do teste.

**Arquivo `Shipping.slnx`**

```xml
<Solution>
  <Project Path="src/Shipping/Shipping.csproj" />
  <Project Path="tests/Checks/Checks.csproj" />
</Solution>
```

**Em `tests/Checks/Checks.csproj`, substitua**

```xml
    <PackageReference Include="xunit.v3" Version="4.0.4" />
    <PackageReference Include="FsCheck.Xunit.v3" Version="3.6.0" />
```

**Por**

```xml
    <PackageReference Include="xunit.v3" Version="4.0.4" />
    <PackageReference Include="Microsoft.AspNetCore.Mvc.Testing" Version="10.0.16" />
    <PackageReference Include="FsCheck.Xunit.v3" Version="3.6.0" />
```

A versão do pacote de teste acompanha a linha 10 do ASP.NET Core. Restaure e confira a compilação pela solução.

```bash
# Máquina
docker compose exec dev dotnet restore Shipping.slnx
docker compose exec dev dotnet build Shipping.slnx -warnaserror
```

## Diferencie o que chegou à rota do que falhou antes dela

Um peso excessivo em JSON válido chega ao manipulador. Um corpo interrompido no primeiro caractere pode falhar durante a leitura. Queremos uma resposta HTTP para os dois casos. Configuramos o tratamento de pedidos inválidos para que o teste possa inspecionar o status. O serviço de Problem Details e o middleware de páginas de status ajudam a preencher respostas de erro que ainda não têm corpo.

**Em `src/Shipping/Program.cs`, substitua**

```csharp
builder.Services.AddSingleton<Quotes>();
var app = builder.Build();

```

**Por**

```csharp
builder.Services.AddSingleton<Quotes>();
builder.Services.AddProblemDetails();
builder.Services.Configure<RouteHandlerOptions>(o => o.ThrowOnBadRequest = false);
var app = builder.Build();
app.UseStatusCodePages();

```

**Em `src/Shipping/Program.cs`, substitua**

```csharp
    if (parcel.Shipment == Guid.Empty || !Postage.Accepts(parcel.Grams))
        return Results.BadRequest();
    try
```

**Por**

```csharp
    if (parcel.Shipment == Guid.Empty || !Postage.Accepts(parcel.Grams))
        return Results.Problem(statusCode: 400, title: "Remessa inválida");
    try
```

**Em `src/Shipping/Program.cs`, substitua**

```csharp
    {
        return Results.Conflict();
    }
```

**Por**

```csharp
    {
        return Results.Problem(statusCode: 409, title: "Remessa já usada com outro peso");
    }
```

Leia o resultado final da rota. A mesma remessa com peso diferente gera `409`. Uma entrada inválida gera `400`. Para os erros que a rota constrói, escolhemos um título legível e uma representação de problema. Um cliente deve tomar a decisão pelo contrato estável, sem precisar interpretar a frase de apresentação.

## Observe também o lado que o cliente não vê

**Arquivo `tests/Checks/HttpTests.cs`**

```csharp
using System.Net;
using System.Net.Http.Json;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Shipping;
using Xunit;

public class HttpTests
{
    [Fact]
    public async Task DuasRequisicoesPreservamUmaEtiqueta()
    {
        var depot = new Depot();
        await using var factory = new WebApplicationFactory<Desk>();
        await using var server = factory.WithWebHostBuilder(b =>
            b.ConfigureTestServices(s => s.AddSingleton<ICarrier>(depot)));
        using var http = server.CreateClient();
        var ct = TestContext.Current.CancellationToken;
        var parcel = new Parcel(Guid.NewGuid(), 500);

        using var first = await http.PostAsJsonAsync("/etiquetas", parcel, ct);
        using var again = await http.PostAsJsonAsync("/etiquetas", parcel, ct);
        using var other = await http.PostAsJsonAsync("/etiquetas", parcel with { Grams = 501 }, ct);

        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal(HttpStatusCode.OK, again.StatusCode);
        var expected = new Label(parcel.Shipment, 500, 1);
        Assert.Equal(expected, await first.Content.ReadFromJsonAsync<Label>(ct));
        Assert.Equal(expected, await again.Content.ReadFromJsonAsync<Label>(ct));
        Assert.Equal(HttpStatusCode.Conflict, other.StatusCode);
        Assert.Equal("application/problem+json", other.Content.Headers.ContentType?.MediaType);
        var problem = await other.Content.ReadFromJsonAsync<ProblemDetails>(ct);
        Assert.Equal(409, problem?.Status);
        Assert.Equal(1, depot.Count);
    }

    [Theory]
    [InlineData("{\"shipment\":\"00000000-0000-0000-0000-000000000000\",\"grams\":500}", 400)]
    [InlineData("{", 400)]
    [InlineData("{\"shipment\":\"11111111-1111-4111-8111-111111111111\",\"grams\":30001}", 400)]
    public async Task RecusaSemEmitir(string json, int status)
    {
        var depot = new Depot();
        await using var factory = new WebApplicationFactory<Desk>();
        await using var server = factory.WithWebHostBuilder(b =>
            b.ConfigureTestServices(s => s.AddSingleton<ICarrier>(depot)));
        using var http = server.CreateClient();
        using var body = new StringContent(json, Encoding.UTF8, "application/json");

        using var response = await http.PostAsync("/etiquetas", body,
            TestContext.Current.CancellationToken);

        Assert.Equal(status, (int)response.StatusCode);
        Assert.Equal(0, depot.Count);
    }

    [Fact]
    public async Task EnderecoDaCotacaoRespeitaOInstanteDeExpiracao()
    {
        var clock = new FakeTimeProvider();
        await using var factory = new WebApplicationFactory<Desk>();
        await using var server = factory.WithWebHostBuilder(b =>
            b.ConfigureTestServices(s => s.AddSingleton<TimeProvider>(clock)));
        using var http = server.CreateClient();
        var ct = TestContext.Current.CancellationToken;

        using var created = await http.PostAsync("/cotacoes/501", null, ct);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var quote = await created.Content.ReadFromJsonAsync<Quote>(ct);
        Assert.NotNull(quote);
        Assert.Equal(1440, quote.Cents);
        var location = created.Headers.Location;
        Assert.Equal($"/cotacoes/{quote.Id}", location?.OriginalString);
        Assert.Equal(quote, await http.GetFromJsonAsync<Quote>(location, ct));

        clock.Advance(TimeSpan.FromMinutes(10));
        using var expired = await http.GetAsync(location, ct);
        Assert.Equal(HttpStatusCode.NotFound, expired.StatusCode);
    }
}
```

Comece pelos dois `PostAsJsonAsync` do primeiro caso. Estamos exercitando o mesmo programa configurado em `Program.cs`. O parâmetro `Desk` dá à fábrica um tipo público da montagem que contém o ponto de entrada. A fábrica inicia a aplicação. Ela não chama `Desk` diretamente.

`WithWebHostBuilder` cria uma fábrica derivada. Em `ConfigureTestServices` registramos por último uma instância conhecida da transportadora. O serviço que pede um único `ICarrier` recebe esse registro. Assim podemos olhar o depósito usado pela aplicação. Cada teste cria seu próprio servidor e seu próprio estado. Se a aplicação passasse a resolver todos os registros de `ICarrier`, precisaríamos rever a substituição.

Observe quatro decisões no teste.

- As duas respostas de sucesso precisam apontar para a etiqueta esperada. Aceitar somente a igualdade entre elas permitiria duas respostas igualmente erradas.
- O terceiro pedido precisa produzir conflito, com tipo de conteúdo e status no corpo. Conferimos também a contagem após a recusa.
- Para enviar JSON truncado, construímos `StringContent`. Serializar uma string com `PostAsJsonAsync` produziria uma string JSON válida, mudando o cenário.
- Na cotação, seguimos o `Location` recebido e movemos um relógio particular. A leitura volta a atravessar a aplicação depois do vencimento.

```bash
# Máquina
./m only HttpTests
./m test --minimum-expected-tests 28
```

O primeiro corpo da teoria combina uma chave zerada com peso permitido. Se enviássemos a mesma chave com `"grams": 0`, o peso também seria inválido. A prova poderia continuar verde se a validação da chave desaparecesse. Conte cinco casos HTTP. Há duas histórias individuais e três entradas da teoria. Se o caso de JSON truncado lançar uma exceção antes de produzir uma resposta, confira a configuração de `ThrowOnBadRequest`. Se a contagem do depósito ficar em zero após uma emissão bem-sucedida, confirme que o teste observa a instância realmente resolvida pelo servidor.

## Exercício · A mensagem certa com o status errado

Em `Program.cs`, mude apenas `statusCode: 409` para `statusCode: 400`. Preserve o título. Compare as duas seleções e depois restaure o contrato.

```bash
# Máquina
./m only RetryTests
./m only HttpTests
```

**Resposta comentada.** A regra do balcão continua lançando `KeyConflict`. A primeira seleção permanece verde. A segunda encontra `BadRequest` quando esperava `Conflict`. Corrija o status e rode `./m test`. Esse defeito ajuda a decidir onde manter a conferência. Há pouco ganho em copiar toda a tabela de preços para a camada HTTP. Há muito ganho em verificar uma decisão que só essa camada toma.

Um último cuidado. Nosso cliente usa alguns dos mesmos tipos C# da aplicação. Uma alteração coordenada dos dois lados pode passar pelo teste e quebrar um consumidor independente. No próximo capítulo vamos sair do processo e ler os campos pelo nome que viaja na rede.

## Onde parar uma investigação

O cliente em memória recebeu a resposta correta. O terminal de Bia informou que não conseguiu se conectar. Qual evidência falta antes de mudar a rota?

**Resposta comentada.** Confirme que o processo iniciou e que o cliente alcança o endereço e a porta em que ele escuta. A prova em memória entrega o pedido à aplicação sem depender dessa ligação. Repita o mesmo corpo ao passar para a rede para manter a comparação útil.

**A seguir** · [O pacote que saiu da máquina](07%20-%20O%20pacote%20que%20saiu%20da%20m%C3%A1quina.md)
