# 3. O contrato que pode dizer não

A nova carteira do clube muda duas condições. A serra custa só R$ 1 a mais, mas a caixa pode pesar no máximo 5 kg. O cliente entrega uma caixa de 5.001 g. A função do capítulo 2 teria de devolver um número. Qual?

Uma colega sugere zero. Joana lembra que alguns assinantes ganham frete grátis. Outro colega sugere um número negativo. O que aconteceria quando o cupom de desconto passasse a multiplicar esse número? Vamos reservar `null` para uma recusa comercial e manter zero como preço válido. Um código de contrato inexistente continua sendo erro de cadastro.

## A proposta que o balcão deve recusar

Joana recebe uma ficha com limite de zero gramas. Se a estratégia aceitar essa configuração, toda caixa vai parecer fora de cobertura. Com uma taxa de −2.000 centavos, uma caixa de um quilo na serra renderia preço negativo. O erro já estava no cadastro, antes de qualquer pesagem. Vamos recusá-lo ao construir a estratégia.

Conserve um único limite físico. Dê nome ao máximo na classe que já protege a balança.

**Em `src/Freight/Tariff.cs`, substitua**

```csharp
    internal static void Validate(int grams)
    {
        if (grams is < 1 or > 30_000)
```

**Por**

```csharp
    internal const int MaxGrams = 30_000;

    internal static void Validate(int grams)
    {
        if (grams is < 1 or > MaxGrams)
```

## Strategy · Um cálculo com configuração

O cliente do cálculo quer fazer a mesma pergunta a políticas diferentes. Deixe que ele dependa de `IRate`. A loja usa a regra pública. O clube guarda o limite e a taxa negociados na construção do objeto.

**Arquivo `src/Freight/Rates.cs`**

```csharp
namespace Freight;

public interface IRate
{
    int? Quote(Parcel item);
}

public sealed class Retail : IRate
{
    public int? Quote(Parcel item) => Rules.Public(item);
}

public sealed class Contract : IRate
{
    private readonly int limit;
    private readonly int hillsFee;

    public Contract(int limit, int hillsFee)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(limit, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(limit, Tariff.MaxGrams);
        ArgumentOutOfRangeException.ThrowIfNegative(hillsFee);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(hillsFee, int.MaxValue - Tariff.Price(limit));
        this.limit = limit;
        this.hillsFee = hillsFee;
    }

    public int? Quote(Parcel item)
    {
        if (item.Grams > limit) return null;
        return checked(Tariff.Price(item.Grams) + (item.Zone == Zone.Hills ? hillsFee : 0));
    }
}

public static class Rates
{
    public static IRate For(string code) => code switch
    {
        "loja" => new Retail(),
        "clube" => new Contract(5000, 100),
        _ => throw new ArgumentException("Contrato desconhecido.", nameof(code))
    };
}
```

A operação `Quote` recebe um pacote válido e devolve centavos ou ausência de oferta. O limite de 30 kg continua sendo uma condição de entrada para o sistema inteiro. O de 5 kg pertence só ao clube. Compare o trabalho para criar outro convênio que aceite 8 kg e cobre R$ 2 na serra. Com os mesmos critérios bastaria outra instância de `Contract`.

Quanto cabe no adicional? A fórmula do capítulo 1 mantém ou aumenta o preço quando o peso cresce. Para um contrato de 5 kg, o maior valor base é 2.150 centavos. O máximo que podemos somar é `int.MaxValue - 2150`. Faça a subtração antes de comparar. Somar primeiro para depois verificar se passou do limite já poderia produzir um inteiro negativo.

[ThrowIfGreaterThan](https://learn.microsoft.com/en-us/dotnet/api/system.argumentoutofrangeexception.throwifgreaterthan?view=net-10.0) aceita a igualdade na fronteira. Mantemos também [`checked` na soma](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/statements/checked-and-unchecked). Se amanhã a tabela ficar mais barata a partir de certo peso, o preço no limite talvez deixe de ser o maior. Nesse caso, precisamos rever a conta do construtor. O controle na soma denuncia o estouro durante uma venda em vez de fornecer um preço inválido. O máximo do tipo é um limite técnico. Um negócio real provavelmente exigiria um teto menor.

Uma função `Func<Parcel, int?>` também poderia capturar os dois valores. O que ganhamos com a interface? Um nome curto para o protocolo de cotação e um lugar comum para encaixar implementações com dependências distintas. O custo inclui mais tipos e navegação entre arquivos. Se a única variação fosse uma taxa constante, uma tabela continuaria atraente.

## Factory · Onde se escolhe a estratégia

`Rates.For` concentra a tradução do código comercial em um objeto preparado para uso. É uma fábrica simples. O padrão Factory Method do catálogo clássico usa um método que subclasses podem redefinir para escolher o produto. Não há essa hierarquia aqui. Quando alguém propuser uma “factory”, peça que mostre **quem escolhe** e **que informação precisa esconder**.

**Arquivo `tests/Checks/StrategyTests.cs`**

```csharp
using Freight;
using Xunit;

public class StrategyTests
{
    [Theory]
    [InlineData("loja", 1001, 1800)]
    [InlineData("clube", 1001, 1500)]
    [InlineData("clube", 5000, 2250)]
    [InlineData("clube", 5001, null)]
    public void UsaContratoSelecionado(string code, int grams, int? cents)
    {
        IRate rate = Rates.For(code);
        Assert.Equal(cents, rate.Quote(new Parcel(grams, Zone.Hills)));
    }

    [Fact]
    public void ClubeNaCidadeNaoCobraSerra()
    {
        var club = Rates.For("clube");
        Assert.Equal(1400, club.Quote(new Parcel(1001, Zone.City)));
    }

    [Theory]
    [InlineData(0, 0, "limit")]
    [InlineData(30_001, 0, "limit")]
    [InlineData(5000, -1, "hillsFee")]
    [InlineData(5000, int.MaxValue - 2149, "hillsFee")]
    public void RecusaCadastroAntesDaPesagem(int grams, int fee, string parameter) =>
        Assert.Throws<ArgumentOutOfRangeException>(parameter, () => new Contract(grams, fee));

    [Fact]
    public void AceitaUltimoCentavoRepresentavel()
    {
        var club = new Contract(5000, int.MaxValue - 2150);
        Assert.Equal(int.MaxValue, club.Quote(new Parcel(5000, Zone.Hills)));
    }

    [Fact]
    public void ErroDeCadastroNaoViraFreteGratis() =>
        Assert.Throws<ArgumentException>(() => Rates.For("clue"));
}
```

```bash
# Máquina
./m only StrategyTests
./m test
```

Confira os 21 exemplos. Compare a última entrada de `RecusaCadastroAntesDaPesagem` com o contrato de `AceitaUltimoCentavoRepresentavel`. Subtrair 2.149 deixa passar um centavo a mais do que subtrair 2.150. Em uma cópia, retire a última chamada a `ThrowIfGreaterThan` e rode `./m only StrategyTests`. Procure a exceção ausente no cadastro. Um teste que cotasse só a cidade deixaria o erro passar porque nunca somaria esse adicional. Restaure a guarda e repita.

Faça a viagem de volta com o mesmo pacote de 1.001 g. Na cidade, o clube cobra 1.400 em lugar de 1.500. Se todas as caixas da tabela fossem para a serra, cobrar o adicional em qualquer endereço faria a suíte passar. Cinco quilos custam 900 + 5 × 250 + 100, ou 2.250 centavos. Um grama depois a regra do clube se recusa a vender. A fábrica não tenta consertar a grafia `clue`. Cair silenciosamente na tabela da loja diante de um erro de cadastro cobraria outro preço.

## Exercício · O novo contrato

Acrescente temporariamente uma entrada `"feira"` com `new Contract(8000, 200)`. Escreva dois exemplos para a serra antes de rodar a classe.

**Resposta comentada.** Com 8.000 g, espere 3.100 centavos. Com 8.001 g, espere `null`. Se precisou criar outra implementação de `IRate`, compare os corpos dos métodos. O que variou foram os dados do contrato. Retire a entrada e os dois exemplos ao concluir.

## Quando manter uma escolha simples

A segunda tabela de preços foi adiada por um ano e a equipe só precisa alterar uma constante. Você ainda dividiria a fórmula em várias classes?

**Resposta comentada.** Uma função com casos de fronteira bem escolhidos pode resolver a alteração. A troca entre políticas merece um contrato quando existem decisões que variam de forma independente e o balcão precisa escolher entre elas. O custo inclui dar nomes, ligar os objetos e garantir o mesmo significado para uma recusa.

**A seguir** · [Duas transportadoras e três unidades](04%20-%20Duas%20transportadoras%20e%20tr%C3%AAs%20unidades.md)
