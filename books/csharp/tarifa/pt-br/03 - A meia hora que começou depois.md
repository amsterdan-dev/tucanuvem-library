# 3. A meia hora que começou depois

Lia entrega dois recibos. O primeiro mostra uma permanência de quarenta minutos. O segundo, quarenta e um. O preço está igual nos dois. Nando explica que os primeiros trinta minutos pagos custam R$ 6,00. Cada fração adicional de vinte minutos custa R$ 2,50.

Uma dúvida ficou na conversa. Se passar dos dez minutos gratuitos, cobramos desde a entrada ou descontamos a tolerância? O operador pega o recibo de quarenta minutos e escreve R$ 6,00. Essa anotação resolve a dúvida. A tolerância é descontada.

## Vermelho · Escolha o par que distingue as hipóteses

Desenhe uma linha do tempo. Em quarenta minutos totais só há trinta pagos. Com quarenta e um, há trinta e um pagos. O minuto a mais inaugura uma fração inteira.

```text
entrada     fim da tolerância       fim da primeira faixa
0 ----------10----------------------40----------------60
    grátis       R$ 6,00                   + R$ 2,50
```

O desenho serve para localizar as fronteiras. Para saber de qual lado fica o próprio instante de corte, leia a tabela de exemplos. `Theory` repete um método com os argumentos de cada linha de `InlineData`. Um caso novo separa as hipóteses. Os demais registram exemplos de controle, inclusive uma permanência nula.

**Em `tests/Checks/MeterTests.cs`, substitua**

```csharp
public class MeterTests
{
    [Fact]
    public void PrimeiroInstantePago()
```

**Por**

```csharp
public class MeterTests
{
    [Theory]
    [InlineData(0, 0)]
    [InlineData(9, 0)]
    [InlineData(11, 600)]
    [InlineData(40, 600)]
    [InlineData(41, 850)]
    public void CobraAFaixaIniciada(int minutes, int expected)
    {
        Assert.Equal(expected, Meter.Price(TimeSpan.FromMinutes(minutes)));
    }

    [Fact]
    public void PrimeiroInstantePago()
```

**Etapa `03r` · vermelho**

```bash
# Máquina
./m only MeterTests
```

Procure o argumento 41. O caixa prometeu 850 e o medidor ainda devolve 600. Se o teste de quarenta acusasse 850, a implementação teria consumido a primeira faixa antes de completar a meia hora paga.

## Verde · Uma faixa a mais

**Em `src/Tarifa/Meter.cs`, substitua**

```csharp
    private const int FirstRate = 600;

    public static int Price(TimeSpan stay) => stay <= Grace ? 0 : FirstRate;
}
```

**Por**

```csharp
    private const int FirstRate = 600;

    public static int Price(TimeSpan stay)
    {
        if (stay <= Grace) return 0;
        if (stay <= Grace + TimeSpan.FromMinutes(30)) return FirstRate;
        return FirstRate + 250;
    }
}
```

**Etapa `03g` · verde**

```bash
# Máquina
./m test
```

A implementação satisfaz os sete casos. Olhe para o último retorno. Imagine uma saída com duas frações adicionais. Ainda recebemos uma só. Marque isso como a próxima regra que falta demonstrar. A etapa atual é um lugar seguro para mudar os nomes e reorganizar a conta.

## Refatoração · Escolha a origem da régua

**Em `src/Tarifa/Meter.cs`, substitua**

```csharp
{
    private static readonly TimeSpan Grace = TimeSpan.FromMinutes(10);
    private const int FirstRate = 600;

    public static int Price(TimeSpan stay)
    {
        if (stay <= Grace) return 0;
        if (stay <= Grace + TimeSpan.FromMinutes(30)) return FirstRate;
        return FirstRate + 250;
    }
}
```

**Por**

```csharp
{
    private static readonly TimeSpan Grace = TimeSpan.FromMinutes(10);
    private static readonly TimeSpan FirstBand = TimeSpan.FromMinutes(30);
    private const int FirstRate = 600;
    private const int ExtraRate = 250;

    public static int Price(TimeSpan stay)
    {
        var paid = stay - Grace;
        if (paid <= TimeSpan.Zero) return 0;
        if (paid <= FirstBand) return FirstRate;
        return FirstRate + ExtraRate;
    }
}
```

**Etapa `03f` · refatoração**

```bash
# Máquina
./m test
```

Agora a tolerância aparece uma vez na subtração. O restante do método pensa em tempo pago. Uma condição com `FirstBand` pode ser lida sem lembrar que a entrada foi dez minutos antes. Isso será útil quando parte da permanência cair em outro dia. Por enquanto trabalhamos com durações válidas e pequenas. Anote uma questão pendente sobre durações negativas.

## Exercício · Uma linha que merece ficar

Suponha que alguém decida apagar o exemplo de quarenta minutos porque já temos o de quarenta e um. Em uma cópia, troque o limite inclusivo de `FirstBand` por exclusivo. Qual teste é indispensável?

**Resposta comentada.** Quarenta minutos totais deixam exatamente trinta pagos. A condição exclusiva pula a primeira faixa e cobra 850. O caso de quarenta e um continua verde. Restaure a comparação. Ao avaliar se um exemplo é redundante, tente encontrar um defeito que só ele consegue mostrar.

## O minuto que esconde a diferença

A equipe está em dúvida entre cobrar blocos iniciados e blocos completos. Consultar o preço exatamente aos sessenta minutos resolve?

**Resposta comentada.** Depois da tolerância e da primeira meia hora, sobram vinte minutos. As duas fórmulas contam um bloco. Aos 41 minutos sobrou apenas um minuto pago além da primeira faixa. Um cálculo já acrescentou a fração e o outro ainda não. Anote o caso dos sessenta minutos para o próximo capítulo. Vamos incluí-lo junto com um tick a mais para impedir que um bloco inteiro conte como dois. Por enquanto são sete casos.

**A seguir** · [O terceiro degrau](04%20-%20O%20terceiro%20degrau.md)
