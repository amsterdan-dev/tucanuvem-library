# 4. Duas transportadoras e três unidades

Os vendedores do Norte e do Sul acabaram de enviar suas tabelas de integração. Joana põe a caixa de 1.001 g sobre o balcão. Antes de olhar o código, complete os dois pedidos.

| Parceiro | Peso de entrada | Região | Resultado | Sem cobertura |
| --- | --- | --- | --- | --- |
| Norte | Quilogramas decimais | C ou S | Reais decimais | Ausência de valor |
| Sul | Blocos iniciados de 100 g | Indicador de serra | Centavos inteiros | −1 |

O Norte precisa receber 1,001 kg. O Sul espera onze blocos. Um sistema que conserve apenas o peso arredondado em quilos perderia a informação necessária para atender aos dois. Mantenha gramas no pacote e faça cada conversão na borda.

## Adapter · Um contrato voltado para cada lado

Imagine duas bibliotecas externas impossíveis de alterar. Vamos representar a operação de cada uma por uma função injetada. Assim o teste pode observar os argumentos que sairiam da livraria e escolher a resposta. As funções são locais e os preços são fictícios.

**Arquivo `src/Freight/Adapters.cs`**

```csharp
namespace Freight;

public sealed class North(Func<decimal, string, decimal?> request) : IRate
{
    public int? Quote(Parcel item)
    {
        var city = item.Zone == Zone.City ? "C" : "S";
        var reais = request(item.Grams / 1000m, city);
        if (reais is null) return null;
        var cents = reais.Value * 100m;
        if (cents < 0 || cents != decimal.Truncate(cents))
            throw new InvalidDataException("Valor inválido do Norte.");
        return checked((int)cents);
    }
}

public sealed class South(Func<int, bool, int> request) : IRate
{
    public int? Quote(Parcel item)
    {
        int packs = 1 + (item.Grams - 1) / 100;
        var result = request(packs, item.Zone == Zone.Hills);
        return result switch
        {
            -1 => null,
            < 0 => throw new InvalidDataException("Código desconhecido do Sul."),
            _ => result
        };
    }
}
```

Leia primeiro de fora para dentro. Os dois objetos implementam `IRate`, portanto um consumidor continua falando de pacotes e centavos. Leia agora do centro para fora. O `m` em `1000m` evita que a divisão descarte o grama do cartão. O Sul arredonda o número de blocos para cima. Só ele interpreta −1 como recusa.

O Norte promete valores em reais com até duas casas. Se chegarem R$ 1,001, o parceiro quebrou o combinado. Arredondar na fronteira esconderia o problema. Multiplicamos por cem e verificamos se sobrou uma fração de centavo antes de converter. A exceção segue para quem opera a integração.

## Monte dois fornecedores de laboratório

O Norte cobra R$ 3 de saída, R$ 10 por quilograma exato e R$ 4 na serra. Recusa acima de 10 kg. O Sul atende só a cidade e cobra 800 centavos mais 50 por bloco. Mantenha essas fórmulas no ponto que monta o laboratório. Um adaptador de transporte real poderia receber um cliente externo.

**Em `src/Freight/Rates.cs`, substitua**

```csharp
    public static IRate For(string code) => code switch
    {
        "loja" => new Retail(),
        "clube" => new Contract(5000, 100),
```

**Por**

```csharp
    public static IRate For(string code) => code switch
    {
        "norte" => new North((kg, area) => kg > 10 ? null :
            3m + kg * 10m + (area == "S" ? 4m : 0m)),
        "sul" => new South((packs, remote) =>
            remote ? -1 : 800 + 50 * packs),
        "loja" => new Retail(),
        "clube" => new Contract(5000, 100),
```

**Arquivo `tests/Checks/AdapterTests.cs`**

```csharp
using Freight;
using Xunit;

public class AdapterTests
{
    [Fact]
    public void NorteRecebeQuilosEDevolveReais()
    {
        var rate = new North((kg, area) =>
        {
            Assert.Equal(1.001m, kg);
            Assert.Equal("S", area);
            return 12.34m;
        });
        Assert.Equal(1234, rate.Quote(new Parcel(1001, Zone.Hills)));
    }

    [Theory]
    [InlineData(1000, 10)]
    [InlineData(1001, 11)]
    public void SulRecebePacotesIniciados(int grams, int packs)
    {
        var rate = new South((units, remote) =>
        {
            Assert.Equal(packs, units);
            Assert.False(remote);
            return 1234;
        });
        Assert.Equal(1234, rate.Quote(new Parcel(grams, Zone.City)));
    }

    [Fact]
    public void DistingueRecusaDeDefeito()
    {
        var box = new Parcel(1, Zone.City);
        Assert.Null(new South((_, _) => -1).Quote(box));
        Assert.Null(new North((_, _) => null).Quote(box));
        Assert.Throws<InvalidDataException>(() => new South((_, _) => -2).Quote(box));
        Assert.Throws<InvalidDataException>(() => new North((_, _) => 1.001m).Quote(box));
    }

    [Theory]
    [InlineData("norte", 1301)]
    [InlineData("sul", 1350)]
    public void ComparaNaMesmaUnidade(string code, int expected) =>
        Assert.Equal(expected, Rates.For(code).Quote(new Parcel(1001, Zone.City)));
}
```

```bash
# Máquina
./m only AdapterTests
./m test
```

Os 27 exemplos passam. Compare o par de resultados para a cidade. O Norte calcula 3 + 1,001 × 10 e devolve 13,01 reais. O Sul calcula 800 + 11 × 50 e devolve 1.350 centavos. Agora podemos comparar 1.301 com 1.350. O exemplo em que as duas funções devolvem o equivalente a 1.234 centavos isola a conversão da tabela de preços.

## Exercício · Uma coincidência no balcão

Substitua `1000m` por `1000` em uma cópia. Que peso mascara o defeito e qual o revela? Depois mude o tratamento do Sul para aceitar qualquer número negativo como recusa.

**Resposta comentada.** Um quilo exato mascara a divisão inteira. A caixa com cartão chega ao Norte como 1 kg e perde um centavo. No Sul, o teste com −2 acusa a perda da distinção entre defeito e recusa. Restaure ambos os trechos. Resolva cada mudança com uma execução independente para conseguir atribuir a falha.

**A seguir** · [O desconto que chegou até a fita](05%20-%20O%20desconto%20que%20chegou%20at%C3%A9%20a%20fita.md)
