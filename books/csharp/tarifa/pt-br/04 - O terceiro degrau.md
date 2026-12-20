# 4. O terceiro degrau

Nando fez outra conta. Quem ficou uma hora pagou seis reais pela primeira meia hora após a tolerância e mais dois e cinquenta pela fração seguinte. Um instante além da hora já deveria custar onze reais. Uma placa que diz “por fração iniciada” cobra pelo começo de uma fração mesmo que o carro saia logo depois.

## Vermelho · Faça duas leituras da mesma régua

**Em `tests/Checks/MeterTests.cs`, substitua**

```csharp
public class MeterTests
{
    [Theory]
    [InlineData(0, 0)]
```

**Por**

```csharp
public class MeterTests
{
    [Fact]
    public void SegundaFracaoExtra()
    {
        var edge = TimeSpan.FromMinutes(60);
        Assert.Equal(850, Meter.Price(edge));
        Assert.Equal(1100, Meter.Price(edge + TimeSpan.FromTicks(1)));
    }

    [Theory]
    [InlineData(0, 0)]
```

**Etapa `04r` · vermelho**

```bash
# Máquina
./m only MeterTests
```

A primeira asserção assegura o valor na borda. A segunda espera 1.100 e recebe 850. Por que mantê-las juntas? As duas expressam uma mudança de preço ao atravessar a mesma fronteira. Se a primeira começar a falhar, investigue-a antes de tirar conclusões sobre a segunda.

## Verde · Siga o caminho tentador

**Em `src/Tarifa/Meter.cs`, substitua**

```csharp
        if (paid <= TimeSpan.Zero) return 0;
        if (paid <= FirstBand) return FirstRate;
        return FirstRate + ExtraRate;
    }
}
```

**Por**

```csharp
        if (paid <= TimeSpan.Zero) return 0;
        if (paid <= FirstBand) return FirstRate;
        if (paid <= FirstBand + TimeSpan.FromMinutes(20))
            return FirstRate + ExtraRate;
        return FirstRate + ExtraRate * 2;
    }
}
```

**Etapa `04g` · verde**

```bash
# Máquina
./m test
```

Oito casos satisfeitos. A proposta de um colega é acrescentar um `if` a cada vinte minutos. Tente escrever o cálculo para uma manhã inteira no papel. Conte quantas comparações só mudam no multiplicador. Esse trabalho repetido indica uma oportunidade de simplificar o desenho. Primeiro vamos registrar quanto a próxima fração custa.

## Outro vermelho · O preço da terceira fração extra

**Em `tests/Checks/MeterTests.cs`, substitua**

```csharp
        Assert.Equal(1100, Meter.Price(edge + TimeSpan.FromTicks(1)));
    }

    [Theory]
```

**Por**

```csharp
        Assert.Equal(1100, Meter.Price(edge + TimeSpan.FromTicks(1)));
    }

    [Theory]
    [InlineData(80, 1100)]
    [InlineData(81, 1350)]
    [InlineData(100, 1350)]
    public void MaisDeUmaFracao(int minutes, int expected) =>
        Assert.Equal(expected, Meter.Price(TimeSpan.FromMinutes(minutes)));

    [Theory]
```

**Etapa `04b` · vermelho**

```bash
# Máquina
./m test
```

Aos oitenta minutos, dez são gratuitos, trinta pertencem à primeira faixa e quarenta completam duas frações extras. Aos oitenta e um precisamos da terceira. Os casos de 81 e 100 pedem 1.350, enquanto a cadeia de condições ainda para em 1.100.

## Verde · Conte inícios em vez de acumular testes condicionais

Escreva três excessos positivos em ticks. Use `p` para a duração de um passo. Para um tick queremos um bloco. Para `p` ticks queremos um. Para `p + 1` queremos dois. Tire um tick antes da divisão inteira e recoloque um bloco depois. Obtemos `1 + (excesso - 1) / p`. Essa dedução pressupõe excesso estritamente positivo.

**Em `src/Tarifa/Meter.cs`, substitua**

```csharp
        if (paid <= TimeSpan.Zero) return 0;
        if (paid <= FirstBand) return FirstRate;
        if (paid <= FirstBand + TimeSpan.FromMinutes(20))
            return FirstRate + ExtraRate;
        return FirstRate + ExtraRate * 2;
    }
}
```

**Por**

```csharp
        if (paid <= TimeSpan.Zero) return 0;
        if (paid <= FirstBand) return FirstRate;
        var ticks = (paid - FirstBand).Ticks;
        var blocks = 1 + (ticks - 1) / TimeSpan.FromMinutes(20).Ticks;
        return checked(FirstRate + (int)blocks * ExtraRate);
    }
}
```

**Etapa `04h` · verde**

```bash
# Máquina
./m test
```

`checked` sinaliza estouro na conversão ou na aritmética integral. Ainda falta estabelecer a maior duração admitida pela aplicação. Não tente contornar um estouro aceitando uma cobrança negativa.

## Refatoração · Dê nome à pergunta que ficou difícil de ler

**Em `src/Tarifa/Meter.cs`, substitua**

```csharp
    private static readonly TimeSpan Grace = TimeSpan.FromMinutes(10);
    private static readonly TimeSpan FirstBand = TimeSpan.FromMinutes(30);
    private const int FirstRate = 600;
    private const int ExtraRate = 250;
```

**Por**

```csharp
    private static readonly TimeSpan Grace = TimeSpan.FromMinutes(10);
    private static readonly TimeSpan FirstBand = TimeSpan.FromMinutes(30);
    private static readonly TimeSpan Step = TimeSpan.FromMinutes(20);
    private const int FirstRate = 600;
    private const int ExtraRate = 250;
```

**Em `src/Tarifa/Meter.cs`, substitua**

```csharp
        if (paid <= TimeSpan.Zero) return 0;
        if (paid <= FirstBand) return FirstRate;
        var ticks = (paid - FirstBand).Ticks;
        var blocks = 1 + (ticks - 1) / TimeSpan.FromMinutes(20).Ticks;
        return checked(FirstRate + (int)blocks * ExtraRate);
    }
}
```

**Por**

```csharp
        if (paid <= TimeSpan.Zero) return 0;
        if (paid <= FirstBand) return FirstRate;
        return checked(FirstRate + StartedBlocks(paid - FirstBand) * ExtraRate);
    }

    private static int StartedBlocks(TimeSpan excess) =>
        checked((int)(1 + (excess.Ticks - 1) / Step.Ticks));
}
```

**Etapa `04f` · refatoração**

```bash
# Máquina
./m test
```

A [extração de função](https://refactoring.com/catalog/extractFunction.html) deixa uma pergunta no chamador e um cálculo curto na implementação. Continuamos exercitando os onze exemplos pela operação pública. A troca da cadeia de condições pela fórmula no passo verde **mudou** resultados. A extração seguinte deve preservá-los. Essa distinção ajuda a revisar uma mudança de cada vez.

## Exercício · Use a fração exata como testemunha

Troque temporariamente `excess.Ticks - 1` por `excess.Ticks`. Que recibo denuncia a diferença mesmo sem precisar acrescentar outro exemplo?

**Resposta comentada.** Aos sessenta minutos totais o excesso é exatamente um passo. A expressão incorreta conta dois. O caso da segunda fração falha já na primeira asserção. Anote mais duas bordas, 80 e 100 minutos. Nos três pontos a divisão recebe um múltiplo exato. Sem subtrair o tick, o cálculo abre a próxima faixa antes da hora. Restaure o cálculo e volte à lista de perguntas do caixa.

**A seguir** · [Os cinquenta centavos que sumiram](05%20-%20Os%20cinquenta%20centavos%20que%20sumiram.md)
