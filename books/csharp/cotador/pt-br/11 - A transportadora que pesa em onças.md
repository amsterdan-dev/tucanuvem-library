# 11. A transportadora que pesa em onças

O depósito guarda uma caixa de 10.001 g para a serra. O Norte para em dez quilos. O Sul atende apenas a cidade. Uma nova transportadora, Serra, aceita justamente esse destino e calcula o frete em onças iniciadas. O contrato cobra 1.800 centavos mais três por onça, até setecentas onças.

Antes de ler o restante, escreva os nomes dos arquivos que espera alterar. Circule aqueles em que apostaria que a palavra “onça” jamais precisará aparecer. Nosso compromisso é preservar a opção original para as filiais que ainda não assinaram o contrato.

## Comece pelas fronteiras que o parceiro enxerga

A unidade de massa combinada é a onça avoirdupois, de 28,349523125 g, conforme o [quadro de equivalências do NIST](https://nvlpubs.nist.gov/nistpubs/hb/2026/NIST.HB.44-2026.pdf#page=536). O parceiro cobra pela fração iniciada. Faça duas previsões. Uma caixa de 28 g exige uma onça. Uma de 29 g exige duas. Em dezesseis onças cabem 453,59237 g. Considere 453 e 454 g. A primeira caixa cabe nessas dezesseis onças. A segunda exige dezessete. Esses dois acertos ainda são possíveis usando 28,35 g por onça, pois o corte passaria a 453,6 g. No exercício final, procure um peso em gramas inteiras que leve a cobranças diferentes. Basta que esse peso caiba em uma das tabelas de conversão e ultrapasse o limite da outra, mesmo que os dois limites estejam a menos de um grama de distância.

**Arquivo `src/Freight/Ridge.cs`**

```csharp
namespace Freight;

public sealed class Ridge(Func<int, int?> request) : IRate
{
    private const decimal GramsPerOunce = 28.349523125m;

    public int? Quote(Parcel item)
    {
        if (item.Zone != Zone.Hills) return null;
        var ounces = (int)decimal.Ceiling(item.Grams / GramsPerOunce);
        var cents = request(ounces);
        if (cents < 0) throw new InvalidDataException("Valor inválido da Serra.");
        return cents;
    }
}
```

Mantenha a recusa da cidade antes da chamada ao fornecedor. O delegado recebe somente o número inteiro de onças. Valores negativos são defeitos deste protocolo. A convenção −1 do Sul não atravessa a fronteira.

**Em `src/Freight/Rates.cs`, substitua**

```csharp
        "sul" => new South((packs, remote) =>
            remote ? -1 : 800 + 50 * packs),
        "loja" => new Retail(),
        "clube" => new Contract(5000, 100),
```

**Por**

```csharp
        "sul" => new South((packs, remote) =>
            remote ? -1 : 800 + 50 * packs),
        "serra" => new Ridge(oz => oz > 700 ? null : 1800 + 3 * oz),
        "loja" => new Retail(),
        "clube" => new Contract(5000, 100),
```

## Uma rede nova sem trocar a antiga

**Em `src/Freight/Route.cs`, substitua**

```csharp
        : next?.Find(item);

    public static Route Standard()
    {
        var south = new Route("sul", Rates.For("sul"));
        return new Route("norte", new Wrapped(new Promotion(Rates.For("norte"))), south);
    }
```

**Por**

```csharp
        : next?.Find(item);

    public static Route Standard() => Build(null);

    public static Route Extended() => Build(new Route("serra", Rates.For("serra")));

    private static Route Build(Route? last)
    {
        var south = new Route("sul", Rates.For("sul"), last);
        return new Route("norte", new Wrapped(new Promotion(Rates.For("norte"))), south);
    }
```

Leia a montagem pelo fim. A rota original termina no Sul. A nova oferece à Serra uma oportunidade se os dois parceiros iniciais recusarem. A campanha e a embalagem pertencem ao Norte. Elas não envolveram acidentalmente a cadeia inteira.

**Arquivo `tests/Checks/ExtensionTests.cs`**

```csharp
using Freight;
using Xunit;

public class ExtensionTests
{
    [Theory]
    [InlineData(28, 1)]
    [InlineData(29, 2)]
    [InlineData(453, 16)]
    [InlineData(454, 17)]
    [InlineData(10001, 353)]
    public void EnviaOncasIniciadas(int grams, int expected)
    {
        var ridge = new Ridge(ounces => { Assert.Equal(expected, ounces); return 2100; });
        Assert.Equal(2100, ridge.Quote(new Parcel(grams, Zone.Hills)));
    }

    [Theory]
    [InlineData(1001, Zone.City, "norte", 1321)]
    [InlineData(1001, Zone.Hills, "norte", 1681)]
    [InlineData(10001, Zone.City, "sul", 5850)]
    [InlineData(30000, Zone.Hills, null, 0)]
    public void PreservaRotasExistentes(int grams, Zone zone, string? carrier, int cents)
    {
        var box = new Parcel(grams, zone);
        var expected = carrier is null ? null : new Offer(carrier, cents);
        Assert.Equal(expected, Route.Standard().Find(box));
        Assert.Equal(expected, Route.Extended().Find(box));
    }

    [Fact]
    public void AtendeTrechoAntesRecusado()
    {
        var box = new Parcel(10001, Zone.Hills);
        Assert.Null(Route.Standard().Find(box));
        Assert.Equal(new Offer("serra", 2859), Route.Extended().Find(box));
        Assert.Null(Route.Extended().Find(new Parcel(30000, Zone.Hills)));
    }

    [Fact]
    public void PreservaDefeitoDoParceiro()
    {
        var ridge = new Ridge(_ => -1);
        Assert.Null(ridge.Quote(new Parcel(28, Zone.City)));
        Assert.Throws<InvalidDataException>(() => ridge.Quote(new Parcel(28, Zone.Hills)));
    }
}
```

```bash
# Máquina
./m only RouteTests
./m only ExtensionTests
./m test
```

Confirme os 63 exemplos. Para a caixa que aguardava no depósito, 352 onças ainda não bastam. São 353, que custam 1.800 + 1.059, totalizando 2.859 centavos. O pacote de 30 kg para a serra continua sem oferta. As duas rotas podem recusar, e essa igualdade também faz parte da comparação.

Comparar só as duas rotas deixaria passar um erro compartilhado. Para 1.001 g na serra, o Norte soma R$ 3,00, R$ 10,01 e o adicional de R$ 4,00. O desconto leva 1.701 centavos a 1.530,9. Arredondamos para 1.531 e somamos 150, chegando a 1.681. Sem o adicional, as duas rotas concordariam nos 1.321 da cidade. Agora cada uma deve coincidir com o preço calculado à mão. Na última linha, a transportadora ausente indica recusa. O zero é ignorado e uma oferta gratuita continuaria sendo um objeto.

## Confira a lista que você escreveu

| Lugar | O que mudou | Por que aqui |
| --- | --- | --- |
| Ridge | Conversão de peso e protocolo | A unidade pertence a um parceiro |
| Rates | Construção e tabela do laboratório | A fábrica conhece as opções instaladas |
| Route | Final opcional da cadeia | A filial escolhe a cobertura |
| ExtensionTests | Fronteiras e equivalência | A prova precisa enxergar os dois planos |

`Parcel`, `Quote`, a transação e as tabelas não mudaram. A fábrica e a montagem precisaram ser editadas. Essa é a contrapartida de ter uma lista explícita de fornecedores. Para três parceiros conhecidos, conseguimos auditar quem pode atender a quem em poucas linhas.

## Exercício · O arredondamento disfarçado

Experimente usar 28,35 g por onça. Os casos de 28 e 29 g bastam para encontrar o problema? Descubra uma caixa pequena que separe as duas tabelas.

**Resposta comentada.** Com a constante aproximada, vinte onças cabem exatamente em 567 g. Com a constante contratada, vinte onças correspondem a 566,9904625 g. Uma caixa de 567 g precisa da 21ª onça. Acrescente `[InlineData(567, 21)]` ao teste de conversão, observe a falha com a aproximação e restaure a precisão. Desfaça a edição do teste por enquanto. No início do capítulo seguinte vamos incorporar esse exemplo à suíte comum.

**A seguir** · [O balcão em HTTP](12%20-%20O%20balc%C3%A3o%20em%20HTTP.md)
