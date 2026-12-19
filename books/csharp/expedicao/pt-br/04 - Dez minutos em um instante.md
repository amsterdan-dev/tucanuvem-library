# 4. Dez minutos em um instante

Bia pede uma cotação às 14h20. Quando a fila anda, o relógio muda para 14h30. A regra diz que o preço vale por dez minutos. O servidor deve aceitar aquela cotação exatamente às 14h30?

Antes de responder, compare com a falha da transportadora. Em um caso dependemos de quando o relógio avança. No outro, de quando a resposta se perde. Há uma habilidade comum aos dois testes. Precisamos conseguir escolher o acontecimento relevante.

## Qual é o papel do substituto?

Em vez de ligar para a transportadora, usamos objetos que fazem o papel dela. A [classificação de dublês de teste](https://martinfowler.com/bliki/TestDouble.html) ajuda a explicar o que esperamos desses objetos.

| Papel | O que nos permite fazer |
| --- | --- |
| Stub | Programar uma resposta ou uma falha |
| Fake | Usar uma implementação funcional simplificada, como o depósito em memória |
| Spy | Consultar o que aconteceu, como a contagem de tentativas |
| Mock | Declarar uma interação esperada e verificar se o colaborador respeitou o acordo |

Esses papéis podem coexistir. Em `LostReply`, programamos a perda e contamos as tentativas. Em `Depot` há uma pequena implementação da regra de unicidade. O perigo é copiar para o dublê uma suposição que a transportadora real não cumpre.

Agora considere duas falhas consecutivas. O balcão pode insistir indefinidamente? Nosso acordo permite uma repetição. Depois dela o resultado continua incerto e o chamador recebe a exceção.

**Arquivo `tests/Checks/CarrierTests.cs`**

```csharp
using Shipping;
using Xunit;

public class CarrierTests
{
    private sealed class Unreachable : ICarrier
    {
        public int Calls { get; private set; }

        public Label Issue(Guid key, Parcel parcel)
        {
            Calls++;
            throw new TimeoutException();
        }
    }

    [Fact]
    public void DepoisDaSegundaTentativaOResultadoContinuaIncerto()
    {
        var carrier = new Unreachable();
        var desk = new Desk(carrier);

        Assert.Throws<TimeoutException>(() => desk.Send(new Parcel(Guid.NewGuid(), 1)));

        Assert.Equal(2, carrier.Calls);
    }
}
```

```bash
# Máquina
./m only CarrierTests
```

O mesmo objeto produz o erro e guarda quantas vezes foi chamado. A asserção sobre a contagem se justifica pelo limite combinado. Se o teste exigisse uma ordem específica de chamadas internas para montar o pedido, uma simples reorganização poderia quebrá-lo sem que Bia percebesse diferença.

## Troque a fonte do tempo

Decidimos que o instante de vencimento é exclusivo. Uma cotação criada às 14h20 vale enquanto o relógio marcar um instante anterior às 14h30. Cada cotação tem seu próprio prazo.

**Arquivo `src/Shipping/Quotes.cs`**

```csharp
using System.Collections.Concurrent;

namespace Shipping;

public record Quote(Guid Id, int Grams, int Cents, DateTimeOffset ExpiresAt);

public sealed class Quotes(TimeProvider clock)
{
    private readonly ConcurrentDictionary<Guid, Quote> entries = new();

    public Quote Create(int grams)
    {
        var quote = new Quote(Guid.NewGuid(), grams, Postage.Cents(grams),
            clock.GetUtcNow().AddMinutes(10));
        entries[quote.Id] = quote;
        return quote;
    }

    public Quote? Current(Guid id)
    {
        if (!entries.TryGetValue(id, out var quote)) return null;
        return clock.GetUtcNow() < quote.ExpiresAt ? quote : null;
    }
}

public static class QuoteRoutes
{
    public static void MapQuoteRoutes(this WebApplication app)
    {
        app.MapPost("/cotacoes/{grams:int}", (int grams, Quotes quotes) =>
        {
            if (!Postage.Accepts(grams)) return Results.BadRequest();
            var quote = quotes.Create(grams);
            return Results.Created($"/cotacoes/{quote.Id}", quote);
        });

        app.MapGet("/cotacoes/{id:guid}", (Guid id, Quotes quotes) =>
            quotes.Current(id) is { } quote ? Results.Ok(quote) : Results.NotFound());
    }
}
```

`Quotes` recebe um relógio. O mesmo objeto atende à criação e à consulta, inclusive quando os pedidos HTTP usam escopos diferentes. Um identificador desconhecido e uma cotação vencida aparecem como indisponíveis. O cliente não precisa distinguir esses casos neste contrato.

O mapa em memória suporta acesso simultâneo. Ele não remove entradas vencidas, nem persiste após um reinício. É suficiente para uma sessão curta de laboratório. Um serviço duradouro precisaria de uma política de retenção.

**Em `src/Shipping/Program.cs`, substitua**

```csharp
builder.Services.AddScoped<Desk>();
var app = builder.Build();
```

**Por**

```csharp
builder.Services.AddScoped<Desk>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<Quotes>();
var app = builder.Build();
```

**Em `src/Shipping/Program.cs`, substitua**

```csharp
app.Run();
```

**Por**

```csharp
app.MapQuoteRoutes();
app.Run();
```

O servidor usa `TimeProvider.System`. O projeto de testes, por sua vez, ganha um relógio controlável. Mantenha a dependência adicional só nele.

**Em `tests/Checks/Checks.csproj`, substitua**

```xml
    <PackageReference Include="xunit.v3" Version="4.0.4" />
  </ItemGroup>
```

**Por**

```xml
    <PackageReference Include="xunit.v3" Version="4.0.4" />
    <PackageReference Include="Microsoft.Extensions.TimeProvider.Testing" Version="10.11.1" />
  </ItemGroup>
```

```bash
# Máquina
./m dotnet restore tests/Checks
```

**Arquivo `tests/Checks/QuoteTests.cs`**

```csharp
using Microsoft.Extensions.Time.Testing;
using Shipping;
using Xunit;

public class QuoteTests
{
    [Fact]
    public void DezMinutosSaoUmLimiteExclusivo()
    {
        var start = new DateTimeOffset(2026, 12, 17, 14, 20, 0, TimeSpan.Zero);
        var clock = new FakeTimeProvider(start);
        var quotes = new Quotes(clock);
        var quote = quotes.Create(501);

        Assert.Equal(1440, quote.Cents);
        Assert.Equal(start.AddMinutes(10), quote.ExpiresAt);
        clock.Advance(TimeSpan.FromMinutes(10) - TimeSpan.FromTicks(1));
        Assert.Equal(quote, quotes.Current(quote.Id));

        clock.Advance(TimeSpan.FromTicks(1));
        Assert.Null(quotes.Current(quote.Id));
    }

    [Fact]
    public void AValidadePertenceACadaCotacao()
    {
        var clock = new FakeTimeProvider();
        var quotes = new Quotes(clock);
        var first = quotes.Create(500);
        clock.Advance(TimeSpan.FromMinutes(1));
        var second = quotes.Create(500);

        clock.Advance(TimeSpan.FromMinutes(9));

        Assert.Null(quotes.Current(first.Id));
        Assert.Equal(second, quotes.Current(second.Id));
        Assert.Null(quotes.Current(Guid.Empty));
    }
}
```

O primeiro teste começa em um instante UTC determinado. Um tick de `TimeSpan` representa 100 nanossegundos. Avançamos até o último tick de validade, conferimos o preço e avançamos mais um. No segundo caso, quando a primeira cotação vence, a segunda ainda tem um minuto. Um prazo global para o depósito inteiro quebraria esse exemplo.

O [FakeTimeProvider](https://learn.microsoft.com/en-us/dotnet/core/extensions/timeprovider-testing) muda o tempo percebido pelos colaboradores que receberam esse objeto. Uma chamada direta a `DateTimeOffset.UtcNow` escaparia do controle.

```bash
# Máquina
./m only QuoteTests
./m test --minimum-expected-tests 20
```

Troque temporariamente `<` por `<=` em `Current`. Repita a primeira seleção. Os dois testes devem chegar ao vencimento e encontrar uma cotação onde esperavam ausência. Restaure `<`. Faça a prova completa sem adicionar nenhuma espera real.

## Exercício · Uma expectativa no próprio dublê

Na classe `CarrierTests`, experimente acrescentar os membros abaixo. O colaborador deve aceitar a primeira emissão e rejeitar chamadas adicionais.

```csharp
    private sealed class FirstCall : ICarrier
    {
        private int calls;
        public Label Issue(Guid key, Parcel parcel)
        {
            Assert.Equal(1, ++calls);
            return new Label(parcel.Shipment, parcel.Grams, 1);
        }
    }

    [Fact]
    public void SemFalhaUmaChamadaBasta()
    {
        var parcel = new Parcel(Guid.NewGuid(), 1);
        Assert.Equal(1, new Desk(new FirstCall()).Send(parcel).Number);
    }
```

Rode `./m only CarrierTests`. Essa expectativa, sozinha, comprova que a transportadora foi chamada? Retire os membros do exercício ao terminar para conservar as contagens do livro.

**Resposta comentada.** O dublê acusa uma chamada extra no momento em que ela ocorre. Se o balcão fabricar a resposta sem chamar a transportadora, a asserção interna nunca roda. Para exigir exatamente uma chamada precisamos conferir a contagem também ao final. Esse cuidado é especialmente importante quando a interação representa uma cobrança. Para uma consulta sem efeito, exigir uma contagem rígida pode apenas impedir uma otimização legítima.

## Um teste que pode passar na hora errada

Você poderia provar o instante exato de vencimento dormindo dez minutos antes da consulta? Compare uma execução que acorda um segundo depois do prazo com uma que acorda no próprio limite.

**Resposta comentada.** Um segundo depois, tanto a regra que aceita a igualdade quanto a que a rejeita já recusam a cotação. Acordar tarde esconde o erro. Fixar o relógio permite visitar o limite em todas as rodadas e reservar um teste separado para a integração com o ambiente.

**A seguir** · [A falha que os exemplos deixaram passar](05%20-%20A%20falha%20que%20os%20exemplos%20deixaram%20passar.md)
