# 5. O desconto que chegou até a fita

A livraria anuncia 10% de desconto no frete. A embalagem reforçada custa R$ 1,50 e fica fora da campanha. Para enviar a caixa de Joana pelo Norte, alguém calculou R$ 13,06. Outra pessoa calculou R$ 13,21. Qual das duas concedeu desconto também sobre a fita?

Faça a conta em centavos. O preço base é 1.301. Com desconto, 1.170,9 vira 1.171. Some 150 e obtenha 1.321. Se somar primeiro a embalagem, 1.451 × 0,9 dá 1.305,9. Arredondando, 1.306. Os quinze centavos de diferença são exatamente 10% da embalagem.

## Decorator · Preserve a pergunta

O objeto externo recebe o mesmo tipo de pedido e oferece o mesmo protocolo do objeto que envolve. Pode acrescentar uma responsabilidade e devolver o resultado a outro objeto do mesmo tipo. Não precisamos criar subclasses para Norte com promoção, Norte com promoção e embalagem, Sul com embalagem e todas as combinações seguintes.

**Arquivo `src/Freight/Extras.cs`**

```csharp
namespace Freight;

public sealed class Wrapped(IRate inner) : IRate
{
    public int? Quote(Parcel item) => checked(inner.Quote(item) + 150);
}

public sealed class Promotion(IRate inner) : IRate
{
    public int? Quote(Parcel item)
    {
        if (inner.Quote(item) is not int cents) return null;
        return (int)decimal.Round(cents * 0.90m, 0, MidpointRounding.AwayFromZero);
    }
}
```

Em `Wrapped` a soma usa um inteiro anulável. Somar 150 a `null` preserva a ausência de oferta. Em `Promotion` precisamos primeiro obter um inteiro para arredondar. A política comercial determina que meio centavo positivo suba para o centavo seguinte. O caso de 105 centavos distingue esse acordo do arredondamento ao inteiro par mais próximo.

## A ordem vira parte da regra

Leia a montagem começando no par de parênteses mais interno. O adaptador `North` original produz a tarifa. A promoção reduz o preço. A embalagem acrescenta o custo fixo ao resultado.

**Arquivo `tests/Checks/DecoratorTests.cs`**

```csharp
using Freight;
using Xunit;

public class DecoratorTests
{
    private static readonly Parcel Box = new(1001, Zone.City);

    [Fact]
    public void DescontoNaoAlcancaEmbalagem()
    {
        var north = Rates.For("norte");
        Assert.Equal(1321, new Wrapped(new Promotion(north)).Quote(Box));
        Assert.Equal(1306, new Promotion(new Wrapped(north)).Quote(Box));
        Assert.Equal(1301, north.Quote(Box));
    }

    [Fact]
    public void MeioCentavoSobeSemConsultarDuasVezes()
    {
        int calls = 0;
        var rate = new South((_, _) => { calls++; return 105; });
        Assert.Equal(95, new Promotion(rate).Quote(Box));
        Assert.Equal(1, calls);
    }

    [Fact]
    public void MantemRecusaMesmoComEmbalagem()
    {
        var rate = new Wrapped(new Promotion(Rates.For("sul")));
        Assert.Null(rate.Quote(new Parcel(1, Zone.Hills)));
    }
}
```

```bash
# Máquina
./m only DecoratorTests
./m test
```

São 30 testes. A caixa de Joana identifica a ordem correta. O caso de meio centavo acrescenta um contador. Uma implementação que chamasse o parceiro para verificar se há preço e depois repetisse a chamada para calcular o desconto poderia receber respostas diferentes ou pagar por duas consultas. Aqui contar chamadas protege um efeito observável para o parceiro.

Compare `North` e `Wrapped`. Os dois contêm outra operação. O primeiro traduz unidades e sinais de um protocolo diferente. O segundo recebe e oferece `IRate`. Na revisão, leia as assinaturas dos dois lados antes de escolher o nome do padrão.

## Exercício · O que vale zero

No fim de `MantemRecusaMesmoComEmbalagem`, antes da chave de fechamento do método, experimente duas verificações temporárias com `Box`. Construa um `South` que devolva zero e envolva-o apenas em `Wrapped`. Repita com −1. Deixe o teste de meio centavo intacto. Qual dos dois clientes pode comprar a embalagem?

**Resposta comentada.** Um frete gratuito continua oferecendo o serviço e a embalagem custa 150. Sem cobertura, o total continua ausente. Converter `null` em zero antes de decorar permitiria vender embalagem para um destino que ninguém atende. Confira com `Assert.Equal(150, new Wrapped(new South((_, _) => 0)).Quote(Box));` e `Assert.Null(new Wrapped(new South((_, _) => -1)).Quote(Box));`. Execute `./m only DecoratorTests`. Continuam sendo três testes, agora com duas verificações extras. Retire só essas duas linhas e confirme os 30 casos com `./m test`.

## O recibo como explicação

Joana encontra 1.306 centavos em um orçamento para o qual esperava 1.321. Em vez de abrir a calculadora, procure na diferença uma pista sobre o que entrou na promoção.

**Resposta comentada.** Os quinze centavos de diferença correspondem a dez por cento da embalagem de 150. Se a fita recebeu desconto, o cálculo da promoção deve ter recebido o valor já embalado. Inverta a ordem dos objetos e confirme que o preço base da transportadora continuou o mesmo.

**A seguir** · [Quem tem o direito de responder](06%20-%20Quem%20tem%20o%20direito%20de%20responder.md)
