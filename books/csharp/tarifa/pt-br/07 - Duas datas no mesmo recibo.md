# 7. Duas datas no mesmo recibo

Nando tomou três decisões para o pátio fictício. A tolerância vale uma vez por entrada. A primeira faixa e o teto recomeçam à meia-noite. O relógio de referência usa deslocamento fixo UTC−03. Um veículo que sai exatamente à meia-noite não ocupa tempo na data seguinte.

Antes de programar, calcule o preço entre 23h45 e 00h01. Dos dezesseis minutos, dez são gratuitos. Sobram cinco minutos na primeira data e um na segunda. Cada parte abre uma primeira faixa. A resposta esperada é R$ 12,00. Com entrada às 23h55 e saída às 00h06 sobra só um minuto pago, inteiro na segunda data.

## Vermelho · Duas medidas de tempo

Escreva a tabela usando a meia-noite como referência. A entrada é convertida para UTC para obrigar o código a lidar com duas representações de instante. O [guia de tipos de data e hora do .NET](https://learn.microsoft.com/en-us/dotnet/standard/datetime/choosing-between-datetime) explica por que escolhemos `DateTimeOffset` para os instantes e `TimeSpan` para as durações.

**Arquivo `tests/Checks/CalendarTests.cs`**

```csharp
using Tarifa;
using Xunit;

public class CalendarTests
{
    private static readonly DateTimeOffset Midnight =
        new(2026, 12, 18, 0, 0, 0, TimeSpan.FromHours(-3));

    [Theory]
    [InlineData(15, 0, 600)]
    [InlineData(15, 1, 1200)]
    [InlineData(5, 5, 0)]
    [InlineData(5, 6, 600)]
    [InlineData(150, 150, 3200)]
    [InlineData(15, 1441, 2800)]
    public void CortaNoHorarioDoPatio(int before, int after, int expected)
    {
        var start = Midnight.AddMinutes(-before).ToUniversalTime();
        var end = Midnight.AddMinutes(after);
        Assert.Equal(expected, Meter.Between(start, end).Cents);
    }
}
```

Dê à assinatura nova a implementação mais simples que aproveita a antiga. A operação `Quote` do capítulo 5 só conhece uma duração.

**Em `src/Tarifa/Meter.cs`, substitua**

```csharp
    private const int ExtraRate = 250;
    private const int DailyCap = 1600;

    public static Amount Quote(TimeSpan stay) => new(Price(stay));
```

**Por**

```csharp
    private const int ExtraRate = 250;
    private const int DailyCap = 1600;

    public static Amount Between(DateTimeOffset entry, DateTimeOffset exit) =>
        Quote(exit - entry);

    public static Amount Quote(TimeSpan stay) => new(Price(stay));
```

**Etapa `07r` · vermelho**

```bash
# Máquina
./m only CalendarTests
```

Procure três diferenças. O recibo das 23h45 até 00h01 recebe 600 em vez de 1.200. Na permanência de 150 minutos de cada lado da meia-noite, dois tetos somam 3.200, mas saiu um só, de 1.600. Na última linha do teste, os 15 minutos anteriores à meia-noite e os 1.441 seguintes ocupam **três datas**. Esperávamos 600 + 1.600 + 600. Saíram 1.600. A subtração preservou a duração e descartou a informação necessária para escolher o teto e a primeira faixa.

## Verde · Corte depois de descontar

**Em `src/Tarifa/Meter.cs`, substitua**

```csharp
    private const int DailyCap = 1600;

    public static Amount Between(DateTimeOffset entry, DateTimeOffset exit) =>
        Quote(exit - entry);

    public static Amount Quote(TimeSpan stay) => new(Price(stay));
```

**Por**

```csharp
    private const int DailyCap = 1600;

    public static Amount Between(DateTimeOffset entry, DateTimeOffset exit)
    {
        var elapsed = exit - entry;
        ArgumentOutOfRangeException.ThrowIfLessThan(elapsed, TimeSpan.Zero);
        if (elapsed <= Grace) return new(0);
        var offset = TimeSpan.FromHours(-3);
        var cursor = entry.ToOffset(offset) + Grace;
        var total = 0;
        while (cursor < exit)
        {
            var next = new DateTimeOffset(cursor.Date.AddDays(1), offset);
            var limit = next < exit ? next : exit;
            total += DayPrice(limit - cursor);
            cursor = limit;
        }
        return new(total);
    }

    public static Amount Quote(TimeSpan stay) => new(Price(stay));
```

**Etapa `07g` · verde**

```bash
# Máquina
./m test
```

O cursor começa no primeiro instante pago. O menor entre a próxima meia-noite e a saída encerra o segmento. O teste que atravessa duas meias-noites soma 600, 1.600 e 600. Observe como chamar `Price` dentro do laço concederia outra tolerância em cada segmento. `DayPrice` já sabe receber tempo pago.

## Vermelho · Delimite o serviço

O pátio aceita até 31 períodos de 24 horas. Estadias maiores são tratadas no balcão de mensalistas. A condição limita também o trabalho de separar os dias. A data local da entrada e a da saída podem estar a 31 viradas de distância mesmo que a primeira e a última data estejam incompletas.

**Arquivo `tests/Checks/WindowTests.cs`**

```csharp
using Tarifa;
using Xunit;

public class WindowTests
{
    [Theory]
    [InlineData(-1)]
    [InlineData(44641)]
    public void RecusaJanelaForaDoContrato(int minutes)
    {
        var entry = DateTimeOffset.UnixEpoch;
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            Meter.Between(entry, entry.AddMinutes(minutes)));
    }

    [Fact]
    public void AdmiteTrintaEUmDiasAContarDaMeiaNoite()
    {
        var entry = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.FromHours(-3));
        Assert.Equal(49600, Meter.Between(entry, entry.AddDays(31)).Cents);
    }
}
```

**Etapa `07b` · vermelho**

```bash
# Máquina
./m only WindowTests
```

O caso negativo já é recusado. Os 31 dias a contar da meia-noite custam 49.600 centavos. Uma duração de 44.641 minutos ainda passa sem a exceção esperada.

## Verde · Estabeleça a janela

**Em `src/Tarifa/Meter.cs`, substitua**

```csharp
        var elapsed = exit - entry;
        ArgumentOutOfRangeException.ThrowIfLessThan(elapsed, TimeSpan.Zero);
        if (elapsed <= Grace) return new(0);
        var offset = TimeSpan.FromHours(-3);
```

**Por**

```csharp
        var elapsed = exit - entry;
        ArgumentOutOfRangeException.ThrowIfLessThan(elapsed, TimeSpan.Zero);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(elapsed, TimeSpan.FromDays(31));
        if (elapsed <= Grace) return new(0);
        var offset = TimeSpan.FromHours(-3);
```

**Etapa `07h` · verde**

```bash
# Máquina
./m test
```

## Refatoração · Leia uma operação por vez

**Em `src/Tarifa/Meter.cs`, substitua**

```csharp
        ArgumentOutOfRangeException.ThrowIfGreaterThan(elapsed, TimeSpan.FromDays(31));
        if (elapsed <= Grace) return new(0);
        var offset = TimeSpan.FromHours(-3);
        var cursor = entry.ToOffset(offset) + Grace;
        var total = 0;
        while (cursor < exit)
        {
            var next = new DateTimeOffset(cursor.Date.AddDays(1), offset);
            var limit = next < exit ? next : exit;
            total += DayPrice(limit - cursor);
            cursor = limit;
        }
        return new(total);
    }

```

**Por**

```csharp
        ArgumentOutOfRangeException.ThrowIfGreaterThan(elapsed, TimeSpan.FromDays(31));
        if (elapsed <= Grace) return new(0);
        var offset = TimeSpan.FromHours(-3);
        var segments = SplitDays(entry.ToOffset(offset) + Grace, exit);
        return new(segments.Sum(DayPrice));
    }

    private static IEnumerable<TimeSpan> SplitDays(DateTimeOffset cursor, DateTimeOffset exit)
    {
        while (cursor < exit)
        {
            var next = new DateTimeOffset(cursor.Date.AddDays(1), cursor.Offset);
            var limit = next < exit ? next : exit;
            yield return limit - cursor;
            cursor = limit;
        }
    }

```

**Etapa `07e` · refatoração**

```bash
# Máquina
./m test
```

Os 27 casos devem continuar verdes. Extraímos a divisão em dias e mantivemos o cálculo da próxima meia-noite. `cursor.Offset` conserva o deslocamento do pátio. Cada `yield return` entrega um intervalo a `Sum`, que aplica `DayPrice` antes de somar.

## Quando mudar a conta também muda uma resposta

A guarita recebe bilhetes atuais. Imagine agora uma biblioteca que precise aceitar até o último dia que o .NET representa. O que ocorre se a saída for `DateTimeOffset.MaxValue`? Como construir a meia-noite seguinte?

Faça uma cópia da pasta no estado `07e`. Como no capítulo 1, separe nome e porta no `.env` da cópia e rode `./m up` nela. Acrescente temporariamente este método **dentro** de `WindowTests` e rode `./m only WindowTests`. Conserve a cópia para repetir a prova depois.

```csharp
    [Fact]
    public void UltimaData()
    {
        var end = DateTimeOffset.MaxValue;
        Assert.Equal(600, Meter.Between(end.AddMinutes(-11), end).Cents);
    }
```

Onze minutos deixam um minuto pago. Esperamos 600, mas `AddDays(1)` lança `ArgumentOutOfRangeException` antes da comparação de preço. Extrair o método preservou inclusive essa limitação. Para o contrato ampliado, o próximo passo é uma correção de comportamento. Vamos calcular o tempo até a virada sem construir a data seguinte.

No projeto de estudo, que continua com os 27 exemplos do pátio, faça a mudança abaixo. Aplique a mesma alteração na cópia com o teste extra.

**Em `src/Tarifa/Meter.cs`, substitua**

```csharp
        ArgumentOutOfRangeException.ThrowIfGreaterThan(elapsed, TimeSpan.FromDays(31));
        if (elapsed <= Grace) return new(0);
        var offset = TimeSpan.FromHours(-3);
        var segments = SplitDays(entry.ToOffset(offset) + Grace, exit);
        return new(segments.Sum(DayPrice));
    }

    private static IEnumerable<TimeSpan> SplitDays(DateTimeOffset cursor, DateTimeOffset exit)
    {
        while (cursor < exit)
        {
            var next = new DateTimeOffset(cursor.Date.AddDays(1), cursor.Offset);
            var limit = next < exit ? next : exit;
            yield return limit - cursor;
            cursor = limit;
        }
    }

```

**Por**

```csharp
        ArgumentOutOfRangeException.ThrowIfGreaterThan(elapsed, TimeSpan.FromDays(31));
        if (elapsed <= Grace) return new(0);
        var segments = SplitDays(entry.ToUniversalTime() + Grace, exit);
        return new(segments.Sum(DayPrice));
    }

    private static IEnumerable<TimeSpan> SplitDays(DateTimeOffset cursor, DateTimeOffset exit)
    {
        var offset = TimeSpan.FromHours(-3);
        while (cursor < exit)
        {
            var clock = (cursor.UtcDateTime.TimeOfDay + offset + TimeSpan.FromDays(1))
                .Ticks % TimeSpan.TicksPerDay;
            var untilMidnight = TimeSpan.FromTicks(TimeSpan.TicksPerDay - clock);
            var left = exit - cursor;
            var part = left < untilMidnight ? left : untilMidnight;
            yield return part;
            cursor += part;
        }
    }

```

**Etapa `07f` · cálculo do intervalo até a virada**

```bash
# Máquina
./m test
```

Repita `./m only WindowTests` na cópia. O novo exemplo deve retornar 600 sem exceção. Se sua versão da biblioteca prometer suporte até a última data, conserve `UltimaData` na suíte dela. Sem essa prova, a conta antiga passa nos 27 exemplos do pátio. No projeto do curso, a data extrema serve de comparação em separado. Encerre a cópia com `./m down`, volte à pasta original e retome o projeto de estudo com os 27 casos. A operação pública pode ser lida como três ações. Valide a janela, desconte uma vez e some as cobranças diárias. `SplitDays` produz uma duração por vez. A aritmética agora calcula o tempo até a virada sem precisar construir a data de amanhã.

Às 02h UTC são 23h no pátio. A soma de 2 com −3 seria negativa. Acrescentar 24 horas antes de obter o resto da divisão por um dia dá 23. Às 03h UTC o resto é zero e o próximo corte fica a um dia inteiro. O segmento tem sempre duração positiva enquanto o cursor anteceder a saída. Isso garante que o laço avance.

Um deslocamento fixo é parte desta regra de estudo. Ele não representa todas as mudanças históricas ou futuras de um fuso horário. Para outra localidade, consulte a zona e reconstrua os exemplos de transição antes de reutilizar a fórmula.

## Exercício · Desloque a fronteira

Troque o deslocamento por zero em uma cópia. Rode os casos de calendário e depois os exemplos de duração do medidor.

**Resposta comentada.** Os horários que cercam a meia-noite do pátio agora podem cair na mesma data UTC. Os exemplos que só recebem duração continuam verdes. Restaure o deslocamento e confirme os 27 casos. A operação a usar com recibos datados é `Between`.

## Uma tolerância ou duas?

O carro entra às 23h45 e sai às 00h05. Compare descontar dez minutos uma vez na entrada com começar outra tolerância à meia-noite.

**Resposta comentada.** Descontando uma vez, há cinco minutos pagos de cada lado da meia-noite. Cada trecho abre uma primeira faixa de R$ 6,00. Se você der outra tolerância, a segunda faixa some. É por isso que a ordem entre aplicar a tolerância e dividir as datas faz parte do contrato.

**A seguir** · [Um segundo que custa seis reais](08%20-%20Um%20segundo%20que%20custa%20seis%20reais.md)
