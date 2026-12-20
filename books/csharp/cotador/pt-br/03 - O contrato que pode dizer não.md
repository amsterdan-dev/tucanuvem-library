# 3. O contrato que pode dizer não

A nova carteira do clube muda duas condições. A serra custa só R$ 1 a mais, mas a caixa pode pesar no máximo 5 kg. O cliente entrega uma caixa de 5.001 g. A função do capítulo 2 teria de devolver um número. Qual?

Uma colega sugere zero. Joana lembra que alguns assinantes ganham frete grátis. Outro colega sugere um número negativo. O que aconteceria quando o cupom de desconto passasse a multiplicar esse número? Vamos reservar `null` para uma recusa comercial e manter zero como preço válido. Um código de contrato inexistente continua sendo erro de cadastro.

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

public sealed class Contract(int limit, int hillsFee) : IRate
{
    public int? Quote(Parcel item)
    {
        if (item.Grams > limit) return null;
        return Tariff.Price(item.Grams) + (item.Zone == Zone.Hills ? hillsFee : 0);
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

Confira os 16 exemplos. Faça a viagem de volta com o mesmo pacote de 1.001 g. Na cidade, o clube cobra 1.400 em lugar de 1.500. Se todas as caixas da tabela fossem para a serra, cobrar o adicional em qualquer endereço faria a suíte passar. Cinco quilos custam 900 + 5 × 250 + 100, ou 2.250 centavos. Um grama depois a regra do clube se recusa a vender. A fábrica não tenta consertar a grafia `clue`. Cair silenciosamente na tabela da loja diante de um erro de cadastro cobraria outro preço.

## Exercício · O novo contrato

Acrescente temporariamente uma entrada `"feira"` com `new Contract(8000, 200)`. Escreva dois exemplos para a serra antes de rodar a classe.

**Resposta comentada.** Com 8.000 g, espere 3.100 centavos. Com 8.001 g, espere `null`. Se precisou criar outra implementação de `IRate`, compare os corpos dos métodos. O que variou foram os dados do contrato. Retire a entrada e os dois exemplos ao concluir.

## Quando manter uma escolha simples

A segunda tabela de preços foi adiada por um ano e a equipe só precisa alterar uma constante. Você ainda dividiria a fórmula em várias classes?

**Resposta comentada.** Uma função com casos de fronteira bem escolhidos pode resolver a alteração. A troca entre políticas merece um contrato quando existem decisões que variam de forma independente e o balcão precisa escolher entre elas. O custo inclui dar nomes, ligar os objetos e garantir o mesmo significado para uma recusa.

**A seguir** · [Duas transportadoras e três unidades](04%20-%20Duas%20transportadoras%20e%20tr%C3%AAs%20unidades.md)
