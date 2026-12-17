# 3. O primeiro grama a mais

A balança mostra 501 g. Bia espera R$ 14,40. O orçamento de uma filial indica R$ 12,00. Para uma caixa de 750 g os dois orçamentos concordam.

Antes de procurar o código, escreva qual valor você aceitaria em 499, 500, 501, 749, 750 e 751 g. A tabela fictícia do depósito cobra R$ 12,00 até 500 g e R$ 2,40 por **fração iniciada** de 250 g acima disso. Aceita de 1 g a 30 kg, inclusive.

## Escreva a regra em uma unidade só

O leitor da balança fornece gramas inteiros. O preço será um inteiro em centavos. O objetivo é testar a cobrança de uma fração de peso sem misturar conversão de unidade, separador decimal ou formatação de moeda.

**Arquivo `src/Shipping/Postage.cs`**

```csharp
namespace Shipping;

public static class Postage
{
    public static bool Accepts(int grams) => grams is >= 1 and <= 30_000;

    public static int Cents(int grams)
    {
        if (!Accepts(grams)) throw new ArgumentOutOfRangeException(nameof(grams));
        int extra = Math.Max(0, grams - 500);
        int blocks = (extra + 249) / 250;
        return 1200 + 240 * blocks;
    }
}
```

Subtraímos a franquia e limitamos o excedente a zero. Na divisão inteira de valores não negativos, acrescentar 249 antes de dividir por 250 faz 1 a 250 virarem um bloco e 251 a 500 virarem dois. A validação vem antes da aritmética. Um peso negativo extremo não precisa sequer passar pela subtração.

Vamos aplicar os limites também à emissão. A rota usa o predicado para recusar um pedido ruim sem emitir etiqueta. O cálculo protege os demais chamadores lançando uma exceção para argumentos inválidos. A operação de cotação virá na próxima etapa.

**Em `src/Shipping/Program.cs`, substitua**

```csharp
{
    if (parcel.Shipment == Guid.Empty || parcel.Grams <= 0)
        return Results.BadRequest();
```

**Por**

```csharp
{
    if (parcel.Shipment == Guid.Empty || !Postage.Accepts(parcel.Grams))
        return Results.BadRequest();
```

## Dê um nome à regra e um lugar a cada exemplo

**Arquivo `tests/Checks/PostageTests.cs`**

```csharp
using Shipping;
using Xunit;

public class PostageTests
{
    [Theory]
    [InlineData(1, 1200)]
    [InlineData(499, 1200)]
    [InlineData(500, 1200)]
    [InlineData(501, 1440)]
    [InlineData(749, 1440)]
    [InlineData(750, 1440)]
    [InlineData(751, 1680)]
    [InlineData(30_000, 29_520)]
    public void CobraPorFracaoIniciada(int grams, int cents)
    {
        Assert.Equal(cents, Postage.Cents(grams));
    }

    [Theory]
    [InlineData(int.MinValue)]
    [InlineData(-1)]
    [InlineData(0)]
    [InlineData(30_001)]
    [InlineData(int.MaxValue)]
    public void RejeitaPesoForaDaTabela(int grams)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Postage.Cents(grams));
    }
}
```

O `Fact` anterior contava uma história com seu próprio cenário. Uma `Theory` permite repetir a mesma pergunta com dados diferentes. Cada `InlineData` aparece como um caso identificável. Mantenha a resposta esperada visível. Se o teste repetir a conta da implementação para obter a expectativa, as duas contas podem cobrar o mesmo valor errado.

Como conferir 30 kg sem confiar no código? Dos 30 mil gramas retire 500. Os 29.500 restantes fecham exatamente 118 blocos. São 28.320 centavos adicionais, ou 29.520 ao todo.

```bash
# Máquina
./m only PostageTests
./m test --minimum-expected-tests 17
```

Espere oito exemplos de preço e cinco recusas. A suíte inteira agora executa 17 casos. Confira que foram descobertas as linhas da tabela. Para examinar os nomes de todos os casos dessa classe, execute a seleção com saída detalhada.

```bash
# Máquina
docker compose exec dev dotnet test --project tests/Checks --filter-class PostageTests --output Detailed
```

## Coloque o orçamento da filial na bancada

Em `Postage.cs`, troque temporariamente a linha que calcula os blocos por esta.

```csharp
        int blocks = extra / 250;
```

Rode `./m only PostageTests`. Na nossa execução, falharam exatamente três valores.

| Peso | Esperado em centavos | Filial |
| --- | --- | --- |
| 501 g | 1440 | 1200 |
| 749 g | 1440 | 1200 |
| 751 g | 1680 | 1440 |

Em 750 g há um bloco inteiro acima da franquia. Esse exemplo sozinho teria aprovado a filial. Em 501 g aparece o menor excedente que ela deixou de cobrar. Restaure `int blocks = (extra + 249) / 250;` e execute a suíte completa.

## Exercício · Se fosse preciso cortar um teste

Para manter somente **dois** casos que distingam o início da cobrança adicional e o último peso da franquia, quais você salvaria? O que ficaria sem defesa?

**Resposta comentada.** Guardaria 500 e 501. Juntos mostram onde acaba a franquia. Poderíamos, entretanto, cobrar uma única taxa fixa para qualquer excedente e ainda passar. A dupla 750 e 751 torna visível a entrada do segundo bloco. Um critério para conservar um teste é conseguir descrever uma mudança incorreta que ele impede. A seguir vamos precisar de uma fronteira parecida, medida em tempo.

**A seguir** · [Dez minutos em um instante](04%20-%20Dez%20minutos%20em%20um%20instante.md)
