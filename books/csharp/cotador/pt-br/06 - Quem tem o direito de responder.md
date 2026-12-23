# 6. Quem tem o direito de responder

Um cliente quer a opção mais barata. A gerente acaba de assinar um contrato que exige oferecer o Norte sempre que houver cobertura. Joana percebe que os dois pedidos levam a algoritmos diferentes. Uma caixa de dez quilos na cidade custa 9.420 centavos pelo Norte com campanha e embalagem. O Sul cobraria 5.800.

Se a prioridade for o menor preço, será preciso consultar todos os fornecedores elegíveis e comparar ofertas equivalentes. A gerente confirma a outra regra para o piloto. Primeiro tentamos o Norte. Diante de uma recusa comercial, passamos ao Sul, que não participa da campanha. Se ninguém aceitar, a atendente saberá que não há rota.

## Chain of Responsibility · Pare na primeira resposta

Vamos carregar o nome de quem ofereceu o preço junto com o valor. Cada elo conhece um fornecedor e pode delegar ao próximo. O último não tem sucessor.

**Arquivo `src/Freight/Route.cs`**

```csharp
namespace Freight;

public sealed record Offer(string Carrier, int Cents);

public sealed class Route(string code, IRate price, Route? next = null)
{
    public Offer? Find(Parcel item) => price.Quote(item) is int cents
        ? new Offer(code, cents)
        : next?.Find(item);

    public static Route Standard()
    {
        var south = new Route("sul", Rates.For("sul"));
        return new Route("norte", new Wrapped(new Promotion(Rates.For("norte"))), south);
    }
}
```

Observe a linha que testa `is int cents`. Zero satisfaz a condição. Uma exceção atravessa o método e chega ao chamador. Só a ausência de oferta transfere a responsabilidade ao próximo elo. Se trocarmos essa distinção por uma captura genérica de exceções, um defeito no primeiro contrato começará a desviar pedidos para outro parceiro.

A montagem usa dois padrões já conhecidos. A fábrica resolve o parceiro e os decoradores montam a política do Norte. O elo nunca precisa saber qual unidade chega ao outro lado.

**Arquivo `tests/Checks/RouteTests.cs`**

```csharp
using Freight;
using Xunit;

public class RouteTests
{
    [Theory]
    [InlineData(1001, "norte", 1321)]
    [InlineData(10000, "norte", 9420)]
    [InlineData(10001, "sul", 5850)]
    public void PriorizaPrimeiraAceitacao(int grams, string carrier, int cents)
    {
        var result = Route.Standard().Find(new Parcel(grams, Zone.City));
        Assert.Equal(new Offer(carrier, cents), result);
    }

    [Fact]
    public void TodosPodemRecusar() =>
        Assert.Null(Route.Standard().Find(new Parcel(10001, Zone.Hills)));

    [Fact]
    public void ZeroInterrompeABusca()
    {
        var bomb = new South((_, _) => throw new InvalidOperationException());
        var route = new Route("brinde", new South((_, _) => 0), new Route("outro", bomb));
        Assert.Equal(new Offer("brinde", 0), route.Find(new Parcel(1, Zone.City)));
    }

    [Fact]
    public void FalhaTecnicaNaoAutorizaTroca()
    {
        var defect = new South((_, _) => -2);
        var route = new Route("defeito", defect, Route.Standard());
        Assert.Throws<InvalidDataException>(() => route.Find(new Parcel(1, Zone.City)));
    }
}
```

```bash
# Máquina
./m only RouteTests
./m test
```

Trinta e seis casos passam. Separe os três cenários por peso. A 10 kg o Norte ainda aceita. Para 10.001 g na cidade só o Sul aceita e cobra 101 blocos. Na serra a mesma caixa fica sem opção. O último fornecedor de `ZeroInterrompeABusca` lança uma exceção se chegar a ser chamado. Esse teste prova que a busca parou quando devia.

## Quando uma lista caberia melhor

Para dois fornecedores fixos, um laço sobre uma lista ordenada também resolveria a busca. A cadeia ganha valor quando precisamos montar finais diferentes e reaproveitar a receita de montagem dos primeiros elos. Cada montagem cria novas instâncias, pois o sucessor fica fixo na construção. Vamos colocar essa hipótese à prova quando chegar a terceira transportadora. Uma cadeia longa ou construída com dados externos pede limites de tamanho e atenção a ciclos. A nossa composição nasce pronta com referências imutáveis para o próximo elo.

## Exercício · Auditoria da escolha

Troque na montagem a prioridade de Norte e Sul. Qual exemplo denuncia imediatamente a mudança? A ausência de rota na serra também muda?

**Resposta comentada.** Em 1.001 g na cidade o nome muda para Sul e o preço para 1.350. Em 10 kg, o preço menor do Sul também quebra o acordo de prioridade. A caixa de 10.001 g na serra continua sem rota. Restaure a ordem. Um teste que verifique apenas se existe oferta deixaria passar a quebra de contrato.

**A seguir** · [O segundo clique de Joana](07%20-%20O%20segundo%20clique%20de%20Joana.md)
