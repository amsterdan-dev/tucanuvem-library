# 5. A falha que os exemplos deixaram passar

Bia encontrou uma cobrança baixa demais em uma caixa de pouco mais de um quilo. A suíte confere o peso mínimo, as duas primeiras mudanças de faixa e o peso máximo. Tudo passa.

Poderíamos acrescentar algumas caixas perto de um quilo. Antes disso, tente responder a uma pergunta diferente. **Dado o valor pago, qual é a caixa mais pesada que esse valor permite despachar?**

## Leia a tarifa ao contrário

R$ 12,00 compram capacidade para 500 g. Cada R$ 2,40 adicional compra 250 g. Um preço correto deve pagar capacidade suficiente para o peso da caixa. Ao remover o último bloco pago, ela já não deve caber. Uma caixa dentro da franquia dispensa esse último teste.

Essa é uma propriedade. Ela deve valer em todo o domínio, inclusive para valores que ninguém escreveu na tabela de exemplos. O teste trabalha de volta do preço para a capacidade e dispensa repetir o arredondamento da implementação.

**Em `tests/Checks/Checks.csproj`, substitua**

```xml
    <PackageReference Include="xunit.v3" Version="4.0.4" />
    <PackageReference Include="Microsoft.Extensions.TimeProvider.Testing" Version="10.11.1" />
```

**Por**

```xml
    <PackageReference Include="xunit.v3" Version="4.0.4" />
    <PackageReference Include="FsCheck.Xunit.v3" Version="3.6.0" />
    <PackageReference Include="Microsoft.Extensions.TimeProvider.Testing" Version="10.11.1" />
```

Use o pacote de integração com [xUnit v3](https://www.nuget.org/packages/FsCheck.Xunit.v3). O namespace do atributo permanece `FsCheck.Xunit`.

**Arquivo `tests/Checks/PostageProperties.cs`**

```csharp
using FsCheck;
using FsCheck.Fluent;
using FsCheck.Xunit;
using Shipping;
using Xunit;

public record Weight(int Grams);

public static class Samples
{
    public static Arbitrary<Weight> Valid() =>
        Arb.From(Gen.Choose(1, 30_000).Select(n => new Weight(n)), Smaller);

    private static IEnumerable<Weight> Smaller(Weight weight)
    {
        for (int step = weight.Grams / 2; step > 0; step /= 2)
            yield return new Weight(weight.Grams - step);
    }
}

public class PostageProperties
{
    [Property(Arbitrary = new[] { typeof(Samples) }, MaxTest = 300)]
    public void CompraACapacidadeMinima(Weight weight)
    {
        int extra = Postage.Cents(weight.Grams) - 1200;
        Assert.True(extra >= 0);
        Assert.Equal(0, extra % 240);

        int capacity = 500 + 250 * (extra / 240);
        Assert.True(weight.Grams <= capacity);
        Assert.True(extra == 0 || weight.Grams > capacity - 250);
    }

    [Property(MaxTest = 100)]
    public void NaoVendeForaDaTabela(int sample)
    {
        int distance = (int)(Math.Abs((long)sample) % 1_000_000);
        Assert.Throws<ArgumentOutOfRangeException>(() => Postage.Cents(-distance));
        Assert.Throws<ArgumentOutOfRangeException>(() => Postage.Cents(30_001 + distance));
    }
}
```

`Valid` escolhe pesos entre 1 e 30 mil. Um tipo próprio, `Weight`, evita mudar a geração de todo inteiro usado em outros argumentos. `Smaller` propõe candidatos menores para investigar uma falha. Por exemplo, a partir de 12 g, ele tenta 6, 9 e 11 g. Quando um candidato também falha, o FsCheck pode continuar a redução a partir dele.

Na segunda propriedade usamos um inteiro gerado para construir dois pesos inválidos. A conversão para `long` acontece antes do valor absoluto para comportar inclusive `int.MinValue`. Essas amostras complementam os extremos explícitos do capítulo 3.

```bash
# Máquina
./m dotnet restore tests/Checks
./m only PostageProperties
./m test --minimum-expected-tests 22
```

O executor conta dois novos testes. Dentro deles o FsCheck roda até 300 exemplos válidos e 100 amostras para as recusas. Encontrar uma violação pode encerrar a geração mais cedo. Passar uma rodada não prova que todos os pesos foram visitados.

## Faça uma falha atravessar a tabela

Em `Postage.Cents`, logo antes de `return 1200 + 240 * blocks;`, insira provisoriamente esta linha.

```csharp
        if (grams is > 1000 and <= 2000) blocks--;
```

```bash
# Máquina
./m only PostageTests
./m only PostageProperties
```

Na primeira execução, os treze exemplos antigos passaram com o defeito. O gerador produziu o seguinte caso, aqui abreviado.

```text
Falsifiable, after 8 tests (6 shrinks)
Replay directly at failing step with (494268408839221208,14730613950296053439,4).
Original:
Weight { Grams = 1858 }
Shrunk:
Weight { Grams = 1001 }
```

A sequência da sua máquina pode ser diferente. A falha pode até escapar de uma rodada. Para repetir a nossa tentativa, mantenha o defeito e troque temporariamente o atributo da primeira propriedade por este.

```csharp
    [Property(Arbitrary = new[] { typeof(Samples) }, MaxTest = 300,
        Replay = "494268408839221208,14730613950296053439,4")]
```

Rode `./m only PostageProperties`. O identificador do passo inclui os valores do gerador e o tamanho. Com as versões e o gerador deste capítulo, a falha apareceu já na primeira tentativa da repetição. Chegamos novamente a 1.001 g. A redução encontra um caso menor entre os candidatos que fornecemos. Não há promessa de um mínimo global para qualquer propriedade. Veja os exemplos de [geração e redução do FsCheck](https://fscheck.github.io/FsCheck/QuickStart.html).

## Transforme a descoberta em um caso permanente

Para 1.001 g, a franquia e dois blocos cobrem apenas 1.000 g. Precisamos de três blocos. O preço é 1.200 + 720 centavos.

**Em `tests/Checks/PostageTests.cs`, substitua**

```csharp
    [InlineData(751, 1680)]
    [InlineData(30_000, 29_520)]
```

**Por**

```csharp
    [InlineData(751, 1680)]
    [InlineData(1001, 1920)]
    [InlineData(30_000, 29_520)]
```

Com o defeito presente, rode `./m only PostageTests`. Localize 1.920 esperados e 1.680 cobrados. Agora retire a linha que diminui `blocks` e restaure o atributo original sem `Replay`. Conserve o novo `InlineData`.

```bash
# Máquina
./m only PostageTests
./m only PostageProperties
./m test --minimum-expected-tests 23
```

A tabela guarda o caso que já conhecemos. A geração volta a procurar outros. Esse equilíbrio nos permite explicar uma falha antiga sem depender de que uma versão futura do gerador produza a mesma sequência.

## Exercício · O que aconteceria se sempre cobrássemos a mais?

Imagine que o cálculo adicionasse um bloco extra a cada peso válido. A verificação `weight.Grams <= capacity` descobriria o problema?

**Resposta comentada.** A caixa ainda caberia. A última asserção exige que ela deixe de caber depois que retiramos um bloco. É essa condição que flagra a cobrança excessiva. Se o objetivo for conferir todos os 30 mil pesos deste domínio pequeno, um laço exaustivo também é viável. A geração se torna especialmente interessante quando combinamos várias entradas e queremos ajuda para explicar uma falha.

**A seguir** · [Até onde chega um cliente em memória](06%20-%20At%C3%A9%20onde%20chega%20um%20cliente%20em%20mem%C3%B3ria.md)
