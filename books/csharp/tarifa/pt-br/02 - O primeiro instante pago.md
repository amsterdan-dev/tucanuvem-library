# 2. O primeiro instante pago

O estacionamento ficou gratuito para todos. Nando pergunta se já pode instalar a correção. Responda mostrando duas permanências. Se só testarmos durações gratuitas, a resposta constante pode sobreviver para sempre.

## Vermelho · Uma diferença mínima

A cancela informa instantes. Um `TimeSpan` admite unidades de 100 nanossegundos, os *ticks*. Usar um tick neste exemplo força a decisão sobre a fronteira, mesmo que o leitor de placas da rua tenha resolução bem menor. O contrato do nosso cálculo recebe a duração tal como foi informada, sem descartar a fração.

**Em `tests/Checks/MeterTests.cs`, substitua**

```csharp
public class MeterTests
{
    [Fact]
    public void DezMinutosAindaSaoGratis()
```

**Por**

```csharp
public class MeterTests
{
    [Fact]
    public void PrimeiroInstantePago()
    {
        var stay = TimeSpan.FromMinutes(10) + TimeSpan.FromTicks(1);
        Assert.Equal(600, Meter.Price(stay));
    }

    [Fact]
    public void DezMinutosAindaSaoGratis()
```

**Etapa `02r` · vermelho**

```bash
# Máquina
./m only MeterTests
```

Deixe o primeiro caso no arquivo. Um deve continuar verde e o novo deve dizer que esperava 600 e recebeu zero. Se o teste acusar 600 no caso gratuito, confira se ainda está usando a versão que cobrava sempre 600. Parta do final de `01g`, que devolve zero, e mantenha os dois testes. Guarde apenas uma versão de cada método.

## Verde · Escolha uma condição que explique os dois resultados

**Em `src/Tarifa/Meter.cs`, substitua**

```csharp
public static class Meter
{
    public static int Price(TimeSpan stay) => 0;
}
```

**Por**

```csharp
public static class Meter
{
    public static int Price(TimeSpan stay) =>
        stay <= TimeSpan.FromMinutes(10) ? 0 : 600;
}
```

**Etapa `02g` · verde**

```bash
# Máquina
./m test
```

A comparação inclusiva aparece no lado gratuito. Tente ler a expressão sem números. “Até o limite, nada. Acima dele, a primeira tarifa.” As duas frases descrevem decisões diferentes e ganharão motivos diferentes para mudar.

## Refatoração · Dê nomes ao que o caixa pode negociar

**Em `src/Tarifa/Meter.cs`, substitua**

```csharp
public static class Meter
{
    public static int Price(TimeSpan stay) =>
        stay <= TimeSpan.FromMinutes(10) ? 0 : 600;
}
```

**Por**

```csharp
public static class Meter
{
    private static readonly TimeSpan Grace = TimeSpan.FromMinutes(10);
    private const int FirstRate = 600;

    public static int Price(TimeSpan stay) => stay <= Grace ? 0 : FirstRate;
}
```

**Etapa `02f` · refatoração**

```bash
# Máquina
./m test
```

`FirstRate` é um inteiro constante em centavos. `Grace` é uma duração criada por uma chamada e guardada em um campo estático somente para leitura. O compilador não permite guardar o resultado dessa chamada em uma constante de C#. A comparação continua a mesma. Os testes continuam com os valores negociados escritos literalmente. Se eles usassem a constante da implementação como expectativa, uma troca equivocada de valor poderia mudar os dois lados da comparação.

O ciclo que [Martin Fowler descreve para o TDD](https://martinfowler.com/bliki/TestDrivenDevelopment.html) reserva tempo para essa revisão. O risco prático de pular a etapa é acumular cada decisão nova em uma expressão que ninguém sabe mais ler.

## Exercício · A comparação que parece equivalente

Em uma cópia, substitua o cálculo por uma comparação de `(int)stay.TotalMinutes` com 10. Execute os dois testes. Restaure o código antes de avançar.

**Resposta comentada.** A conversão descarta a parte fracionária. O primeiro tick pago volta a ser gratuito. Um exemplo com onze minutos completos deixaria o erro passar. Essa diferença justifica conservar o caso minúsculo quando acrescentarmos uma tabela maior.

**A seguir** · [A meia hora que começou depois](03%20-%20A%20meia%20hora%20que%20come%C3%A7ou%20depois.md)
