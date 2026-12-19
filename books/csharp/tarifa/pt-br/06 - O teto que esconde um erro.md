# 6. O teto que esconde um erro

Um motorista deixou o carro pela manhã e voltou no fim do expediente. O programa continuou somando frações. Nando apresenta a outra metade da placa. “Máximo de R$ 16,00 por dia.” Antes de implementar, faça uma previsão. Qual é a primeira permanência que **chega** ao teto? Qual é a primeira que **mostra que o teto existe**?

## Vermelho · Ache o exemplo que realmente distingue as regras

Desenhe duas colunas. Na primeira, some as frações sem parar. Na segunda, pare de somar ao chegar a R$ 16,00. Preencha as linhas de 100, 101, 120 e 121 minutos antes de ler os resultados. Qual é a primeira linha em que as colunas divergem?

A primeira faixa custa 600. Depois de quatro frações extras de 250 chegamos a 1.600. O quarto adicional começa logo depois dos cem minutos totais. Então 101 minutos já chegam ao teto. Sem teto a fórmula também cobraria 1.600. Precisamos da quinta fração para denunciar o erro.

| Minutos | Sem limite | Com limite |
| ---: | ---: | ---: |
| 100 | R$ 13,50 | R$ 13,50 |
| 101 | R$ 16,00 | R$ 16,00 |
| 120 | R$ 16,00 | R$ 16,00 |
| 121 | R$ 18,50 | R$ 16,00 |

Se a unidade de entrada for menor que um minuto, a diferença já existe no primeiro instante depois dos 120 minutos. A tabela trabalha com minutos inteiros para tornar a escolha visível.

**Em `tests/Checks/MeterTests.cs`, substitua**

```csharp
public class MeterTests
{
    [Theory]
    [InlineData(-1)]
```

**Por**

```csharp
public class MeterTests
{
    [Theory]
    [InlineData(101, 1600)]
    [InlineData(120, 1600)]
    [InlineData(121, 1600)]
    [InlineData(1440, 1600)]
    public void LimitaValorDoDia(int minutes, int expected) =>
        Assert.Equal(expected, Meter.Price(TimeSpan.FromMinutes(minutes)));

    [Theory]
    [InlineData(-1)]
```

**Etapa `06r` · vermelho**

```bash
# Máquina
./m only MeterTests
```

Os dois primeiros exemplos concordam com a versão anterior. Em 121 minutos o cálculo chega a 1.850. Em 1.440 minutos, o equivalente a um dia inteiro, a diferença é maior. Um teste com um número grande é útil para comunicar a consequência. O exemplo de fronteira explica quando ela começa.

## Verde · Escolha o menor dos dois valores

**Em `src/Tarifa/Meter.cs`, substitua**

```csharp
        if (paid <= TimeSpan.Zero) return 0;
        if (paid <= FirstBand) return FirstRate;
        return checked(FirstRate + StartedBlocks(paid - FirstBand) * ExtraRate);
    }

```

**Por**

```csharp
        if (paid <= TimeSpan.Zero) return 0;
        if (paid <= FirstBand) return FirstRate;
        var price = checked(FirstRate + StartedBlocks(paid - FirstBand) * ExtraRate);
        return Math.Min(1600, price);
    }

```

**Etapa `06g` · verde**

```bash
# Máquina
./m test
```

A tabela continua determinando o preço bruto. `Math.Min` escolhe o menor entre o preço e o teto. É possível parar a conta mais cedo para entradas enormes. A operação atual foi desenhada para uma fatia de um dia. Ainda precisamos saber o que significa “por dia” quando o carro atravessa a meia-noite.

## Refatoração · Retire a tolerância da conta diária

Antes de ler o trecho seguinte, escreva o que cada método deve receber. Um método recebe a permanência inteira em um único dia. O outro recebe apenas a parte que efetivamente será cobrada.

**Em `src/Tarifa/Meter.cs`, substitua**

```csharp
    private const int FirstRate = 600;
    private const int ExtraRate = 250;

    public static Amount Quote(TimeSpan stay) => new(Price(stay));
```

**Por**

```csharp
    private const int FirstRate = 600;
    private const int ExtraRate = 250;
    private const int DailyCap = 1600;

    public static Amount Quote(TimeSpan stay) => new(Price(stay));
```

**Em `src/Tarifa/Meter.cs`, substitua**

```csharp
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(stay, TimeSpan.Zero);
        var paid = stay - Grace;
        if (paid <= TimeSpan.Zero) return 0;
        if (paid <= FirstBand) return FirstRate;
        var price = checked(FirstRate + StartedBlocks(paid - FirstBand) * ExtraRate);
        return Math.Min(1600, price);
    }

```

**Por**

```csharp
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(stay, TimeSpan.Zero);
        return DayPrice(stay - Grace);
    }

    private static int DayPrice(TimeSpan paid)
    {
        if (paid <= TimeSpan.Zero) return 0;
        if (paid <= FirstBand) return FirstRate;
        var price = checked(FirstRate + StartedBlocks(paid - FirstBand) * ExtraRate);
        return Math.Min(DailyCap, price);
    }

```

**Etapa `06f` · refatoração**

```bash
# Máquina
./m test
```

`Price` valida a duração e desconta a tolerância. `DayPrice` recebe a parte paga. Os dezoito casos passam sem mudar de expectativa. Separar essas operações hoje será útil se amanhã o caixa disser que o limite se renova a cada data, mas a tolerância vale uma vez por entrada.

## Exercício · A informação que faltou no recibo

Dois carros ficaram vinte minutos. Um entrou às dez da manhã e o outro às 23h45. Se a primeira faixa recomeçar em cada data, `Price(TimeSpan)` consegue distinguir os recibos?

**Resposta comentada.** As durações são iguais. O segundo carro passou cinco minutos pagos antes da meia-noite e cinco depois. Dependendo do contrato, isso pode custar duas primeiras faixas. Antes de criar outro parâmetro, consulte o caixa e registre um exemplo com data, horário e deslocamento. É a informação de que o método ainda não dispõe.

**A seguir** · [Duas datas no mesmo recibo](07%20-%20Duas%20datas%20no%20mesmo%20recibo.md)
