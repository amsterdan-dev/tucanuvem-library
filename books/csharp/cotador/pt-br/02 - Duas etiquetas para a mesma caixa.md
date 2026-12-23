# 2. Duas etiquetas para a mesma caixa

Joana encontra uma etiqueta para a cidade e outra para a serra. Ambas pesam 1.001 g. A transportadora pede R$ 4 a mais na serra. Um convênio antigo ainda permite enviar para qualquer uma das regiões pagando só o peso e a saída.

Há duas decisões. A primeira é que destinos o balcão reconhece. A segunda é se o contrato cobra o adicional. Se o nome de cada cliente entrar no cálculo de peso, uma renegociação comercial exigirá mexer na mesma linha que protege a balança.

## Um pequeno vocabulário

Extraia a validação de peso para que a entrada do pedido também a utilize. Preserve a operação pública chamada pelos sete exemplos de ontem.

**Em `src/Freight/Tariff.cs`, substitua**

```csharp
public static class Tariff
{
    public static int Price(int grams)
    {
        if (grams is < 1 or > 30_000)
            throw new ArgumentOutOfRangeException(nameof(grams));

        var kilos = 1 + (grams - 1) / 1000;
        return 900 + 250 * kilos;
```

**Por**

```csharp
public static class Tariff
{
    internal static void Validate(int grams)
    {
        if (grams is < 1 or > 30_000)
            throw new ArgumentOutOfRangeException(nameof(grams));
    }

    public static int Price(int grams)
    {
        Validate(grams);
        var kilos = 1 + (grams - 1) / 1000;
        return 900 + 250 * kilos;
```

Crie um pacote com duas propriedades somente para leitura. O construtor impede que o pacote nasça com uma região inexistente. Experimente, em papel, converter o inteiro 99 para `Zone`. O tipo enumerado permite a conversão. Precisamos decidir o que fazer com esse valor.

**Arquivo `src/Freight/Parcel.cs`**

```csharp
namespace Freight;

public enum Zone { City, Hills }

public sealed record Parcel
{
    public int Grams { get; }
    public Zone Zone { get; }

    public Parcel(int grams, Zone zone)
    {
        Tariff.Validate(grams);
        if (!Enum.IsDefined(zone)) throw new ArgumentOutOfRangeException(nameof(zone));
        Grams = grams;
        Zone = zone;
    }
}

public static class Rules
{
    public static int Public(Parcel item) => Tariff.Price(item.Grams) + (item.Zone switch
    {
        Zone.City => 0,
        Zone.Hills => 400,
        _ => throw new ArgumentOutOfRangeException(nameof(item))
    });

    public static int Calculate(Parcel item, Func<Parcel, int> rule) => rule(item);
}
```

O [switch como expressão](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/operators/switch-expression) cabe na tela inteira. Há dois casos conhecidos e uma recusa explícita. Uma tabela curta de valores estáveis é fácil de revisar em conjunto. Repare na diferença entre aceitar uma terceira região e conceder uma isenção a um cliente de uma região conhecida.

## Uma função como argumento

Leia `Func<Parcel, int>` da esquerda para a direita. O primeiro tipo descreve o pacote que entregaremos à função. O último descreve os centavos que receberemos de volta. A assinatura ainda promete um preço para qualquer pacote válido. Essa promessa vai nos incomodar no capítulo seguinte.

**Arquivo `tests/Checks/RuleTests.cs`**

```csharp
using Freight;
using Xunit;

public class RuleTests
{
    [Theory]
    [InlineData(Zone.City, 1400)]
    [InlineData(Zone.Hills, 1800)]
    public void CobraPorRegiao(Zone zone, int expected)
    {
        var box = new Parcel(1001, zone);
        Assert.Equal(expected, Rules.Calculate(box, Rules.Public));
        Assert.Equal(1400, Rules.Calculate(box, p => Tariff.Price(p.Grams)));
    }

    [Fact]
    public void NaoAceitaRegiaoInventada() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => new Parcel(1, (Zone)99));
}
```

```bash
# Máquina
./m only RuleTests
./m test
```

A primeira chamada passa o próprio método `Rules.Public`. A segunda fornece uma função curta que ignora a região. Para 1.001 g, a tabela pública dá 1.400 ou 1.800 centavos. O convênio devolve 1.400 nas duas regiões. Os dez casos passam.

`Calculate` faz apenas uma chamada. Ele nos permite ver a assinatura do ponto em que o algoritmo muda. Em uma aplicação com um único chamador, uma variável local do tipo `Func<Parcel, int>` e a chamada `rule(box)` bastariam. Antes de promover uma função a um objeto, procure uma informação que o objeto precise guardar ou um comportamento que o nome do método esclareça.

## Exercício · A exceção do cadastro

Um vendedor propõe cadastrar uma região chamada “sem adicional”. Que pedido ficaria impossível de representar com clareza?

**Resposta comentada.** A mesma caixa pode ir à serra com o convênio e continuar precisando de uma transportadora que atenda à serra. Se a isenção substituir a região, perdemos o destino. Mantenha a região no pacote e passe a política de preço separadamente. Em uma cópia, inverta apenas as funções passadas às duas chamadas de `Rules.Calculate` em `CobraPorRegiao`. Preserve as expectativas. Rode `./m only RuleTests`. Na cidade as duas políticas cobram 1.400. Na serra a primeira comparação espera 1.800 e recebe 1.400. Desfaça a troca e confirme os três casos.

**A seguir** · [O contrato que pode dizer não](03%20-%20O%20contrato%20que%20pode%20dizer%20n%C3%A3o.md)
