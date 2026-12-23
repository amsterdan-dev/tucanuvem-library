# 5. Os cinquenta centavos que sumiram

Dois chamados estão à espera. Em um, a saída veio antes da entrada e o medidor liberou a passagem. No outro, a tela de um protótipo mostrou oito reais para um recibo de 850 centavos. São duas decisões. Qual você resolveria primeiro? Registre a previsão. Na montagem a seguir começamos pela duração negativa. O teste do visor reaproveita o arquivo já alterado nessa primeira decisão.

## Vermelho · Gratuito e inválido têm consequências diferentes

Se deixarmos uma permanência negativa passar como gratuita, o operador libera a cancela e perde a oportunidade de corrigir o registro. A biblioteca vai sinalizar o erro com o nome do parâmetro. Quem chama decidirá como orientar a pessoa.

**Em `tests/Checks/MeterTests.cs`, substitua**

```csharp
public class MeterTests
{
    [Fact]
    public void SegundaFracaoExtra()
```

**Por**

```csharp
public class MeterTests
{
    [Fact]
    public void RecusaDuracaoNegativa()
    {
        var error = Assert.Throws<ArgumentOutOfRangeException>(
            () => Meter.Price(TimeSpan.FromTicks(-1)));
        Assert.Equal("stay", error.ParamName);
    }

    [Fact]
    public void SegundaFracaoExtra()
```

**Etapa `05r` · vermelho**

```bash
# Máquina
./m only MeterTests
```

O teste esperava uma exceção e nenhuma foi lançada. Confira o caso de zero antes de mudar a condição. Uma saída no mesmo instante continua permitida e gratuita.

## Verde · Confira a entrada antes de calcular

**Em `src/Tarifa/Meter.cs`, substitua**

```csharp
    public static int Price(TimeSpan stay)
    {
        var paid = stay - Grace;
        if (paid <= TimeSpan.Zero) return 0;
```

**Por**

```csharp
    public static int Price(TimeSpan stay)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(stay, TimeSpan.Zero);
        var paid = stay - Grace;
        if (paid <= TimeSpan.Zero) return 0;
```

**Etapa `05g` · verde**

```bash
# Máquina
./m test
```

A ordem da validação importa. Subtrair a tolerância de `TimeSpan.MinValue` antes dela pode produzir um estouro no lugar do erro de argumento prometido. Guardaremos esse extremo no momento de ampliar a tabela. Por ora, doze casos passam.

## Vermelho · Reproduza o visor do protótipo

O novo exemplo pede um valor que conserve a quantidade em centavos e exponha uma leitura em reais. Amplie também o teste de duração inválida para incluir o menor número de ticks representável. Escreva o teste do visor e traga também a primeira versão da conversão antes de executar. Queremos ver a divergência de preço do protótipo. Se `Quote` estiver ausente, o compilador ainda não deixará o teste rodar. Leia a expressão do visor antes de executar e preveja o resultado.

**Em `tests/Checks/MeterTests.cs`, substitua**

```csharp
public class MeterTests
{
    [Fact]
    public void RecusaDuracaoNegativa()
    {
        var error = Assert.Throws<ArgumentOutOfRangeException>(
            () => Meter.Price(TimeSpan.FromTicks(-1)));
        Assert.Equal("stay", error.ParamName);
    }

```

**Por**

```csharp
public class MeterTests
{
    [Theory]
    [InlineData(-1)]
    [InlineData(long.MinValue)]
    public void RecusaDuracaoNegativa(long ticks)
    {
        var error = Assert.Throws<ArgumentOutOfRangeException>(
            () => Meter.Price(TimeSpan.FromTicks(ticks)));
        Assert.Equal("stay", error.ParamName);
    }

    [Fact]
    public void RepresentaCentavosSemArredondar()
    {
        var price = Meter.Quote(TimeSpan.FromMinutes(41));
        Assert.Equal(850, price.Cents);
        Assert.Equal(8.50m, price.InReais);
    }

```

**Em `src/Tarifa/Meter.cs`, substitua**

```csharp
namespace Tarifa;

public static class Meter
```

**Por**

```csharp
namespace Tarifa;

public readonly record struct Amount(int Cents)
{
    public decimal InReais => Cents / 100;
}

public static class Meter
```

**Em `src/Tarifa/Meter.cs`, substitua**

```csharp
    private const int FirstRate = 600;
    private const int ExtraRate = 250;

    public static int Price(TimeSpan stay)
```

**Por**

```csharp
    private const int FirstRate = 600;
    private const int ExtraRate = 250;

    public static Amount Quote(TimeSpan stay) => new(Price(stay));

    public static int Price(TimeSpan stay)
```

**Etapa `05b` · vermelho**

```bash
# Máquina
./m test
```

O nome da propriedade diz que o resultado será `decimal`. Mesmo assim o teste esperou 8,50 e obteve 8. A divisão aconteceu entre dois inteiros. Ao converter o resultado, a parte fracionária já havia se perdido. O exemplo de seis reais redondos não denunciaria o erro.

## Verde · Escolha a unidade antes da conta

**Em `src/Tarifa/Meter.cs`, substitua**

```csharp
public readonly record struct Amount(int Cents)
{
    public decimal InReais => Cents / 100;
}

```

**Por**

```csharp
public readonly record struct Amount(int Cents)
{
    public decimal InReais => Cents / 100m;
}

```

**Etapa `05f` · verde**

```bash
# Máquina
./m test
```

O sufixo `m` traz o cálculo para `decimal` antes da divisão. O sistema ainda soma em centavos inteiros. `Amount` carrega o nome da unidade até a fronteira de apresentação. É uma escolha para um único estacionamento que trabalha em reais. Uma aplicação com moedas diferentes precisaria representar também a moeda e sua política de arredondamento.

A nova operação `Quote` delega ao cálculo que já testamos. A assinatura antiga permanece disponível para os exemplos anteriores. A introdução de um tipo de valor aqui resolve uma confusão observada em uma operação real do protótipo.

## Exercício · Escolha um caso que faça diferença

Substitua temporariamente o divisor por 100 inteiro e altere o par de expectativas do visor para uma permanência de onze minutos, 600 centavos e seis reais. O teste provoca a mesma falha?

**Resposta comentada.** Não. Tanto a divisão inteira quanto a decimal dão seis nesse exemplo. Restaure o divisor decimal e o caso de 850 centavos. Confira ainda que o mínimo de `long` é recusado com o mesmo nome de parâmetro. Quatorze exemplos agora protegem decisões diferentes.

**A seguir** · [O teto que esconde um erro](06%20-%20O%20teto%20que%20esconde%20um%20erro.md)
