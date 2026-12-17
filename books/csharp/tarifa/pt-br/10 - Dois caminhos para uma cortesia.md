# 10. Dois caminhos para uma cortesia

Uma cafeteria conveniada oferece R$ 2 de desconto no **total** do recibo. A cortesia só pode ser usada uma vez naquela simulação e o saldo mínimo é zero. O visor envia `"voucher": true` quando o motorista apresenta o vale. A omissão mantém o preço de tabela.

Antes de escolher a primeira classe, escreva uma frase que possa ser julgada de fora. “Se eu apresentar o vale após 41 minutos numa tarde comum, o visor deve mostrar 650 centavos.” Marque com o dedo onde espera encontrar mais incerteza. No cálculo do desconto ou na comunicação com o visor?

## Caminho A · Comece pelo visor

Guarde uma cópia de `tests/Checks/ApiTests.cs` fora da pasta do projeto. Experimente este teste no estado que encerrou o capítulo 9. Ele especifica a grafia da nova propriedade, o tipo de dado e o efeito no preço.

**Em `tests/Checks/ApiTests.cs`, substitua**

```csharp

    [Fact]
    public async Task SaidaDepoisDeQuarentaEUmMinutos()
    {
```

**Por**

```csharp

    [Fact]
    public async Task AceitaCortesia()
    {
        using var app = Open();
        using var client = app.CreateClient();
        var ticket = new { entry = Noon.AddMinutes(-41), voucher = true };
        using var response = await client.PostAsJsonAsync("/saidas", ticket, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        Assert.Equal(650, body.GetProperty("cents").GetInt32());
    }

    [Fact]
    public async Task SaidaDepoisDeQuarentaEUmMinutos()
    {
```

**Etapa `10x` · vermelho**

```bash
# Máquina
./m only ApiTests
```

A requisição está bem formada, passa pela rota e recebe 850. O campo adicional ainda é ignorado. Conseguimos pôr um teste em vermelho sem escolher em que objeto o desconto vai morar. Esse é um bom começo quando cliente e servidor ainda estão negociando o contrato.

Podemos manter essa falha à vista e descer para a regra, resolvendo primeiro os exemplos menores com um filtro. No fim será preciso voltar e confirmar o pedido maior. Para **comparar as duas ordens**, restaure agora o arquivo do capítulo 9 e confirme os 32 casos com `./m test`. Em uma equipe que escolheu o caminho A, conservaríamos esse teste durante a implementação.

## Caminho B · Comece pelo total

Há uma segunda pergunta escondida no enunciado. Se a cortesia valer em uma permanência que atravessou a meia-noite, de qual dia a descontamos? Nenhum em particular. Vamos aplicá-la ao total já calculado. Descontar duas vezes transformaria R$ 12 em R$ 8. Nando espera R$ 10.

**Arquivo `tests/Checks/VoucherTests.cs`**

```csharp
using Tarifa;
using Xunit;

public class VoucherTests
{
    [Theory]
    [InlineData(850, 650)]
    [InlineData(1200, 1000)]
    [InlineData(150, 0)]
    [InlineData(0, 0)]
    public void AplicaUmaCortesia(int gross, int net)
    {
        var total = new Amount(gross);
        Assert.Equal(net, total.WithVoucher().Cents);
        Assert.Equal(gross, total.Cents);
    }
}
```

A linha de 150 centavos não ocorre na tabela atual de permanências. Ela representa um total menor que o abatimento, válido para a operação de desconto. Se a regra proibir tais valores, substitua esse exemplo por um caso que exerça o contrato combinado.

**Em `src/Tarifa/Meter.cs`, substitua**

```csharp
public readonly record struct Amount(int Cents)
{
    public decimal InReais => Cents / 100m;
}
```

**Por**

```csharp
public readonly record struct Amount(int Cents)
{
    public Amount WithVoucher() => this;
    public decimal InReais => Cents / 100m;
}
```

**Etapa `10r` · vermelho**

```bash
# Máquina
./m only VoucherTests
```

O método ainda devolve o próprio valor. Três casos falham. O carro isento permanece isento. Observe a última comparação. Ela preserva o valor bruto para quando o cliente quiser ver a economia obtida.

**Em `src/Tarifa/Meter.cs`, substitua**

```csharp
public readonly record struct Amount(int Cents)
{
    public Amount WithVoucher() => this;
    public decimal InReais => Cents / 100m;
}
```

**Por**

```csharp
public readonly record struct Amount(int Cents)
{
    public Amount WithVoucher() => new(Math.Max(0, Cents - 200));
    public decimal InReais => Cents / 100m;
}
```

**Etapa `10g` · verde**

```bash
# Máquina
./m test
```

O limite inferior evita dar troco. Os 36 casos passam. Até aqui não decidimos o nome de um único campo JSON. Este caminho dá respostas rápidas quando a incerteza está nas contas.

## Reencontre a mesma falha

Reaplique o exemplo do caminho A. Ele está repetido aqui para permitir que você siga apenas o caminho B.

**Em `tests/Checks/ApiTests.cs`, substitua**

```csharp

    [Fact]
    public async Task SaidaDepoisDeQuarentaEUmMinutos()
    {
```

**Por**

```csharp

    [Fact]
    public async Task AceitaCortesia()
    {
        using var app = Open();
        using var client = app.CreateClient();
        var ticket = new { entry = Noon.AddMinutes(-41), voucher = true };
        using var response = await client.PostAsJsonAsync("/saidas", ticket, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        Assert.Equal(650, body.GetProperty("cents").GetInt32());
    }

    [Fact]
    public async Task SaidaDepoisDeQuarentaEUmMinutos()
    {
```

**Etapa `10b` · vermelho**

```bash
# Máquina
./m only ApiTests
```

O visor continua recebendo 850, apesar de o teste de 850 para 650 estar verde. Agora a lista de suspeitos diminuiu. O corpo recebido se transforma em um `Ticket` que ainda não sabe representar a decisão do motorista.

**Em `src/Booth/Program.cs`, substitua**

```csharp
    {
        var amount = desk.Now(entry);
        return Results.Ok(new { amount.Cents });
    }
```

**Por**

```csharp
    {
        var amount = desk.Now(entry);
        if (ticket.Voucher) amount = amount.WithVoucher();
        return Results.Ok(new { amount.Cents });
    }
```

**Em `src/Booth/Program.cs`, substitua**

```csharp
    Results.Problem(statusCode: 400, title: "Informe uma entrada nas últimas 744 horas.");

public record Ticket(DateTimeOffset? Entry);
public partial class Program;
```

**Por**

```csharp
    Results.Problem(statusCode: 400, title: "Informe uma entrada nas últimas 744 horas.");

public record Ticket(DateTimeOffset? Entry, bool Voucher = false);
public partial class Program;
```

**Etapa `10h` · verde**

```bash
# Máquina
./m test
```

## Refine os controles

**Em `tests/Checks/ApiTests.cs`, substitua**

```csharp
    }

    [Fact]
    public async Task AceitaCortesia()
    {
        using var app = Open();
        using var client = app.CreateClient();
        var ticket = new { entry = Noon.AddMinutes(-41), voucher = true };
        using var response = await client.PostAsJsonAsync("/saidas", ticket, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        Assert.Equal(650, body.GetProperty("cents").GetInt32());
    }

```

**Por**

```csharp
    }

    [Theory]
    [InlineData(41, true, 650)]
    [InlineData(10, true, 0)]
    [InlineData(41, false, 850)]
    public async Task AceitaCortesia(int minutes, bool voucher, int expected)
    {
        using var app = Open();
        using var client = app.CreateClient();
        var ticket = new { entry = Noon.AddMinutes(-minutes), voucher };
        using var response = await client.PostAsJsonAsync("/saidas", ticket, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        Assert.Equal(expected, body.GetProperty("cents").GetInt32());
    }

```

**Etapa `10f` · controles**

```bash
# Máquina
./m test
```

Trinta e nove casos passam. Mantivemos o exemplo anterior que omite a propriedade. Um cliente antigo e outro que envia `false` devem continuar vendo o mesmo valor. A combinação gratuita evita que o teste aprove uma implementação que simplesmente subtrai 200 da resposta HTTP.

| Primeiro exemplo | Decisão antecipada | Pergunta que ficou aberta |
| --- | --- | --- |
| Pedido do visor | Nome e efeito do campo | O que fazer com um total menor que o vale |
| Operação no valor | Unidade, piso e conservação do bruto | Como o cliente solicita o benefício |

## Exercício · Uma vez por recibo

O cliente controla a propriedade booleana. Isso comprova que uma cafeteria emitiu o vale e que ele jamais será usado duas vezes?

**Resposta comentada.** Só provamos uma aplicação por cálculo. Para resgatar um vale real precisaríamos de uma identidade para o vale, autoridade para emiti-lo e controle de consumo entre pedidos concorrentes. O Tarifa calcula simulações com dados fictícios. O primeiro exemplo de um serviço de resgate poderia ser o segundo pedido com o mesmo código.

**A seguir** · [O espaço no fim da linha](11%20-%20O%20espa%C3%A7o%20no%20fim%20da%20linha.md)
