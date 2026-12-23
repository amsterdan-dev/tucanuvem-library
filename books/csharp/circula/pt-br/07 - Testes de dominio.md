# 7. Testes que descrevem a regra

A devolução de terça foi registrada duas vezes. O segundo pedido chegou na quarta. Se os dois horários parecerem válidos, como você perceberá uma mudança indevida? Guarde a terça como resultado esperado e force as duas chamadas a usarem instantes diferentes. Vamos transformar esse cuidado em um teste repetível.

## Mapa do capítulo

- Criar um projeto xUnit pelo SDK e usar `dotnet test`.
- Descrever comportamentos com estados e instantes fixos.
- Fazer o teste falhar por uma regressão conhecida e corrigir a causa.

## Da demonstração para um contrato executável

O xUnit será restaurado pelo SDK de `dev`. Na primeira execução, o NuGet baixa os pacotes. Se o restore falhar, confira a rede do container antes de investigar a regra de empréstimo.

Na CLI vimos duas chamadas a `Return` com apenas uma mudança efetiva. Se alguém reorganizar a classe, precisamos de um teste que preserve esse comportamento. O teste usa valores de entrada conhecidos, chama o código real e examina os resultados. Um relógio fixo nos testes torna as datas repetíveis.

```bash
# dev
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
# dev
dotnet test Circula.slnx --filter FullyQualifiedName~RepeatedReturnKeepsTheFirstTimestamp
```

No **Arrange**, montamos um empréstimo e controlamos as horas. No **Act**, fazemos duas devoluções. No **Assert**, comparamos o valor que a regra deveria preservar com o valor realmente guardado. A segunda chamada é necessária para testar a repetição. Se as duas horas fossem iguais, uma sobrescrita acidental passaria pelo teste.

Para interpretar uma falha, introduza temporariamente uma regressão. Em `Loan.Return`, retire o bloco `if (ReturnedAt.HasValue)` com seu `return`. Rode o comando novamente. Na falha de `Assert.Equal`, o esperado é 13h UTC e o obtido é 14h UTC. Restaure o bloco e repita. O teste volta a passar. Isso verifica que ele detecta a quebra específica que queremos evitar.

## Amplie a suíte

Um balcão registra a retirada às 9h com deslocamento −03. Outro registra a devolução às 8h30 com deslocamento −04 no mesmo dia. O livro voltou antes de sair? Converta os relógios para UTC e anote quanto tempo o empréstimo durou. Se o sistema conservar os deslocamentos de cada balcão, como você perceberá?

Substitua o arquivo pelo exemplo completo. Além da repetição, ele cobre o estado inicial, a conversão para UTC, a data inválida e os códigos em branco.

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
        loan.Return(Start.AddSeconds(-1));

        Assert.False(loan.IsActive);
        Assert.Equal(first, loan.ReturnedAt);
    }

    [Fact]
    public void LoanStoresBothInstantsInUtc()
    {
        var pickup = new DateTimeOffset(2026, 12, 14, 9, 0, 0, TimeSpan.FromHours(-3));
        var dropoff = new DateTimeOffset(2026, 12, 14, 8, 30, 0, TimeSpan.FromHours(-4));
        var loan = new Loan(Guid.NewGuid(), Guid.NewGuid(), "LEITOR-42", pickup);

        loan.Return(dropoff);

        Assert.Equal(Start, loan.BorrowedAt);
        Assert.Equal(TimeSpan.Zero, loan.BorrowedAt.Offset);
        Assert.Equal(Start.AddMinutes(30), loan.ReturnedAt);
        Assert.Equal(TimeSpan.Zero, loan.ReturnedAt?.Offset);
    }

    [Fact]
    public void ReturnAtBorrowTimeIsAllowed()
    {
        var loan = NewLoan();

        loan.Return(Start);

        Assert.Equal(Start, loan.ReturnedAt);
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
# dev
dotnet test Circula.slnx
```

Compare a devolução no próprio instante da retirada com a de um segundo antes. A primeira encerra o empréstimo. A segunda falha se ele ainda estiver ativo. Agora veja a terceira chamada de `RepeatedReturnKeepsTheFirstTimestamp`. O empréstimo já terminou, por isso até um relógio atrasado deve deixar a primeira data intacta. Em uma cópia, mova a verificação de data para antes da consulta a `ReturnedAt`. Identifique a exceção e restaure a ordem original.

Os relógios marcam 12h e 12h30 em UTC. A retirada durou meia hora. [A igualdade de `DateTimeOffset`](https://learn.microsoft.com/en-us/dotnet/api/system.datetimeoffset.equals?view=net-10.0) compara o instante. As 9h em −03 e as 12h em UTC representam o mesmo instante. Por isso `LoanStoresBothInstantsInUtc` confere também o deslocamento `Offset`, que deve ser zero. Na cópia, retire só `.ToUniversalTime()` da atribuição a `BorrowedAt` em `Loan.cs`. Preveja qual verificação ainda passa e qual acusa −03. Restaure a conversão e repita a prova.

Você deve observar sete casos bem-sucedidos, pois os dois valores de `InlineData` contam separadamente. `Fact` define um teste sem parâmetros e `Theory` repete a mesma propriedade com dados variados. O SDK descobre os testes e executa um *runner*. O restore baixa as dependências NuGet, e as referências de projeto fazem o código de produção ser compilado para os testes.

Leia primeiro o nome do teste que falhou. Depois compare esperado e obtido e identifique se a falha veio de uma asserção ou de uma exceção anterior a ela. A diferença muda onde você vai investigar.

## Rode um teste sem perder o filtro

Ao investigar a devolução repetida, queremos uma resposta rápida de um único teste. Na máquina, repita o filtro. Tire a opção `--filter` para conferir o conjunto.

```bash
# Máquina
docker compose exec dev dotnet test Circula.slnx --filter FullyQualifiedName~RepeatedReturnKeepsTheFirstTimestamp
```

O nome da solução se repete. O filtro muda com a hipótese que queremos verificar. Deixe essa decisão com quem executa o teste. Insira o ramo antes de `help|-h|--help)` e a descrição antes do `HELP` final, como no capítulo 1.

**Acrescente em `m`**

```sh
    test)   dev dotnet test Circula.slnx "$@" ;;
```

**Ajuda de `m`**

```text
  test [opções]           Executar os testes da solução
```

```bash
# Máquina
./m test --filter FullyQualifiedName~RepeatedReturnKeepsTheFirstTimestamp
./m test
```

Confira a quantidade de testes executados em cada rodada. Para escolher um projeto em vez da solução, use o caminho livre. O comando `dotnet test tests/Circula.Domain.Tests` em **dev** vira `./m dotnet test tests/Circula.Domain.Tests` na máquina.

## O que a falha ensina sobre o teste

Imagine trocar `Assert.Equal(first, loan.ReturnedAt)` por `Assert.NotNull(loan.ReturnedAt)`. A versão com o defeito das 14h passaria? Sim. Ela continua tendo uma data. A asserção precisa distinguir a data correta de qualquer outra.

Este exercício protege uma regra que já estava implementada. Para experimentar o ciclo de TDD, escolha uma regra nova e escreva primeiro um teste que falhe pelo motivo esperado. Implemente a menor mudança que o faz passar e reorganize o código com os testes verdes. Aqui basta restaurar o exemplo para seguir o livro.

## O que ainda não sabemos

Esses testes executam dentro de um processo, sem rede e sem banco. Provam regras do objeto. A regra que compara empréstimos de um exemplar precisa ser exercitada no processo HTTP e no PostgreSQL com clientes concorrentes. Nosso roteiro fará isso no [capítulo de integração](15%20-%20Integracao%20de%20ponta%20a%20ponta.md).
