# 7. Testes que descrevem a regra

## Mapa do capítulo

- Criar um projeto xUnit pelo SDK e usar `dotnet test`.
- Descrever comportamentos com estados e instantes fixos.
- Fazer o teste falhar por uma regressão conhecida e corrigir a causa.

## Da demonstração para um contrato executável

Na CLI vimos duas chamadas a `Return` com apenas uma mudança efetiva. Se alguém reorganizar a classe, precisamos de um teste que preserve esse comportamento. O teste usa valores de entrada conhecidos, chama o código real e examina os resultados. Um relógio fixo nos testes torna as datas repetíveis.

```bash
dotnet new xunit --framework net10.0 --output tests/Circula.Domain.Tests
dotnet sln Circula.slnx add tests/Circula.Domain.Tests/Circula.Domain.Tests.csproj
dotnet add tests/Circula.Domain.Tests reference src/Circula.Domain
rm tests/Circula.Domain.Tests/UnitTest1.cs
```

## Escreva primeiro uma única verificação

**Arquivo `tests/Circula.Domain.Tests/LoanTests.cs`**

```csharp
using Circula.Domain.Circulation;
using Xunit;

namespace Circula.Domain.Tests;

public sealed class LoanTests
{
    [Fact]
    public void RepeatedReturnKeepsTheFirstTimestamp()
    {
        // Arrange
        var start = new DateTimeOffset(2026, 12, 14, 12, 0, 0, TimeSpan.Zero);
        var loan = new Loan(Guid.NewGuid(), Guid.NewGuid(), "LEITOR-42", start);
        var first = start.AddHours(1);

        // Act
        loan.Return(first);
        loan.Return(first.AddHours(1));

        // Assert
        Assert.Equal(first, loan.ReturnedAt);
    }
}
```

```bash
dotnet test Circula.slnx --filter FullyQualifiedName~RepeatedReturnKeepsTheFirstTimestamp
```

No **Arrange**, montamos um empréstimo e controlamos as horas. No **Act**, fazemos duas devoluções. No **Assert**, comparamos o valor que a regra deveria preservar com o valor realmente guardado. A segunda chamada é necessária para testar a repetição. Se as duas horas fossem iguais, uma sobrescrita acidental passaria pelo teste.

Para interpretar uma falha, introduza temporariamente uma regressão. Em `Loan.Return`, retire o bloco `if (ReturnedAt.HasValue)` com seu `return`. Rode o comando novamente. Na falha de `Assert.Equal`, o esperado é 13h UTC e o obtido é 14h UTC. Restaure o bloco e repita. O teste volta a passar. Isso verifica que ele detecta a quebra específica que queremos evitar.

## Amplie a suíte

Substitua o arquivo pelo exemplo completo. Além da repetição, ele cobre o estado inicial, a data inválida e os códigos em branco.

**Arquivo `tests/Circula.Domain.Tests/LoanTests.cs`**

```csharp
using Circula.Domain.Circulation;
using Xunit;

namespace Circula.Domain.Tests;

public sealed class LoanTests
{
    private static readonly DateTimeOffset Start =
        new(2026, 12, 14, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void NewLoanIsActive()
    {
        var loan = NewLoan();

        Assert.True(loan.IsActive);
        Assert.Null(loan.ReturnedAt);
    }

    [Fact]
    public void RepeatedReturnKeepsTheFirstTimestamp()
    {
        var loan = NewLoan();
        var first = Start.AddHours(1);

        loan.Return(first);
        loan.Return(first.AddHours(1));

        Assert.False(loan.IsActive);
        Assert.Equal(first, loan.ReturnedAt);
    }

    [Fact]
    public void ReturnBeforeBorrowIsRejected()
    {
        var loan = NewLoan();

        Assert.Throws<ArgumentOutOfRangeException>(() => loan.Return(Start.AddSeconds(-1)));
        Assert.True(loan.IsActive);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void RejectsBlankMemberCode(string code)
    {
        Assert.ThrowsAny<ArgumentException>(() =>
            new Loan(Guid.NewGuid(), Guid.NewGuid(), code, Start));
    }

    private static Loan NewLoan() =>
        new(Guid.NewGuid(), Guid.NewGuid(), "LEITOR-42", Start);
}
```

```bash
dotnet test Circula.slnx
```

Você deve observar cinco casos bem-sucedidos, pois os dois valores de `InlineData` contam separadamente. `Fact` define um teste sem parâmetros e `Theory` repete a mesma propriedade com dados variados. O SDK descobre os testes e executa um *runner*. O restore baixa as dependências NuGet, e as referências de projeto fazem o código de produção ser compilado para os testes.

Leia primeiro o nome do teste que falhou. Depois compare esperado e obtido e identifique se a falha veio de uma asserção ou de uma exceção anterior a ela. A diferença muda onde você vai investigar.

## O que ainda não sabemos

Esses testes executam dentro de um processo, sem rede e sem banco. Provam regras do objeto. A regra que compara empréstimos de um exemplar precisa ser exercitada no processo HTTP e no PostgreSQL com clientes concorrentes. Nosso roteiro fará isso no [capítulo de integração](15%20-%20Integracao%20de%20ponta%20a%20ponta.md).
