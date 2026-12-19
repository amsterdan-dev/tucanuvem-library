# 4. Exemplares e empréstimos

## Mapa do capítulo

- Dar identidade ao exemplar e ao empréstimo.
- Comparar classes, structs e records pela forma como copiam e comparam valores.
- Usar namespaces, construtores, propriedades e acessibilidade para proteger uma regra.
- Modelar a devolução e observar referências e nulabilidade.

## O que vai de uma variável para outra?

Antes de criar as classes do domínio, vamos acompanhar uma atribuição. Num tipo de valor, como `int` ou `struct`, a variável guarda o valor. Atribuir esse valor a outra variável copia o conteúdo. Numa variável de tipo de referência, como uma `class`, a atribuição copia a referência. Duas variáveis podem então acessar e modificar a mesma instância. Uma referência também é passada por valor em uma chamada comum. Reatribuir o parâmetro troca a cópia local da referência. Alterar uma propriedade na instância compartilhada pode ser observado pelo chamador.

**Arquivo `laboratorio/04-copia.cs`**

```csharp
var counter = new MutableCounter { Value = 1 };
var alias = counter;
alias.Value = 2;
Console.WriteLine($"Classe compartilhada: {counter.Value}");
Console.WriteLine($"É a mesma instância: {ReferenceEquals(counter, alias)}");

var shelf = new ShelfNumber(3);
var anotherShelf = shelf;
anotherShelf = new ShelfNumber(4);
Console.WriteLine($"Struct original: {shelf.Value}, cópia reatribuída: {anotherShelf.Value}");

var first = new TitleLabel("O mapa da lua");
var second = new TitleLabel("O mapa da lua");
Console.WriteLine($"Records iguais por valor: {first == second}");
Console.WriteLine($"É a mesma instância: {ReferenceEquals(first, second)}");

sealed class MutableCounter
{
    public int Value { get; set; }
}

readonly struct ShelfNumber(int value)
{
    public int Value { get; } = value;
}

sealed record TitleLabel(string Title);
```

```bash
# dev
dotnet run --file laboratorio/04-copia.cs
```

A classe compartilhada mostra `2`. O valor de `shelf` continua `3`, enquanto `anotherShelf` passa a conter `4`. Os dois records com o mesmo título comparam como iguais e são instâncias distintas. `record` aqui é abreviação de `record class`. Também existe `record struct`, que combina semântica de cópia por valor com igualdade gerada. Uma cópia de struct copia seus campos. Quando um campo contém uma referência, os dois campos ainda podem apontar ao mesmo objeto. [Sistema de tipos do C#](https://learn.microsoft.com/en-us/dotnet/csharp/fundamentals/types/) · [Records em C#](https://learn.microsoft.com/en-us/dotnet/csharp/fundamentals/types/records)

## Do saldo para a história do exemplar

Duas cópias de um mesmo título podem sair em momentos diferentes. Um exemplar tem identidade própria, e um empréstimo aponta para esse exemplar. Quando um empréstimo termina, preservamos o registro com a data de devolução. Isso permite acrescentar histórico sem confundir o estado atual com o que já aconteceu.

Vamos separar o domínio em uma biblioteca de classes. A CLI usa o domínio por meio de uma referência de projeto. Quando tivermos HTTP e banco, o domínio continuará compilando sozinho.

```bash
# dev
dotnet new classlib --framework net10.0 --output src/Circula.Domain
dotnet sln Circula.slnx add src/Circula.Domain/Circula.Domain.csproj
dotnet add src/Circula.Cli reference src/Circula.Domain
rm src/Circula.Domain/Class1.cs
```

A primeira linha também poderia ser executada na máquina como `./m dotnet new classlib --framework net10.0 --output src/Circula.Domain`. Se já criou a biblioteca, evite repetir a criação. Observe que `new`, o modelo, o framework e a pasta continuam à vista. São essas escolhas que você vai reutilizar para criar outros projetos.

O `namespace` dá nome ao agrupamento lógico dos tipos. Pasta e namespace combinam por convenção. O `using` permite escrever o nome curto dos tipos no arquivo que os usa. A referência no `.csproj` é que torna a assembly do domínio acessível à CLI. Posso ter um `using` correto e ainda precisar da referência do projeto.

**Arquivo `src/Circula.Domain/Catalog/Book.cs`**

```csharp
namespace Circula.Domain.Catalog;

public sealed record Book(Guid Id, string Title);
```

**Arquivo `src/Circula.Domain/Circulation/Loan.cs`**

```csharp
namespace Circula.Domain.Circulation;

public sealed class Loan
{
    private Loan() { }

    public Loan(Guid id, Guid bookId, string memberCode, DateTimeOffset borrowedAt)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(memberCode);
        Id = id;
        BookId = bookId;
        MemberCode = memberCode.Trim();
        BorrowedAt = borrowedAt.ToUniversalTime();
    }

    public Guid Id { get; private set; }
    public Guid BookId { get; private set; }
    public string MemberCode { get; private set; } = null!;
    public DateTimeOffset BorrowedAt { get; private set; }
    public DateTimeOffset? ReturnedAt { get; private set; }
    public bool IsActive => ReturnedAt is null;

    public void Return(DateTimeOffset now)
    {
        if (ReturnedAt.HasValue)
        {
            return;
        }

        ArgumentOutOfRangeException.ThrowIfLessThan(now, BorrowedAt);
        ReturnedAt = now.ToUniversalTime();
    }
}
```

**Arquivo `src/Circula.Cli/Program.cs`**

```csharp
using Circula.Domain.Catalog;
using Circula.Domain.Circulation;

var book = new Book(Guid.NewGuid(), "O mapa da lua");
var now = DateTimeOffset.UtcNow;
var loan = new Loan(Guid.NewGuid(), book.Id, "LEITOR-42", now);
var sameLoan = loan;

Console.WriteLine($"{book.Title}: empréstimo ativo? {loan.IsActive}");
sameLoan.Return(now.AddMinutes(10));
loan.Return(now.AddMinutes(20));
Console.WriteLine($"Devolvido em {loan.ReturnedAt:O}. Ativo? {loan.IsActive}");
Console.WriteLine($"Preservou a primeira devolução? {loan.ReturnedAt == now.AddMinutes(10)}");
```

```bash
# dev
dotnet run --project src/Circula.Cli
```

## Identidade, igualdade e estado

Faça uma linha do tempo. Na retirada, `IsActive` vale `True`. Aos dez minutos, `ReturnedAt` recebe um valor. Aos vinte, a segunda chamada encontra a data preenchida. O último `True` confirma que o horário ainda é o de dez minutos, qualquer que seja a hora no computador.

A atribuição `sameLoan = loan` copia a referência ao empréstimo. Quando `sameLoan.Return` muda o objeto, `loan.IsActive` também passa a ler `false`. Uma segunda devolução mantém o primeiro timestamp. `Guid` e `DateTimeOffset` são tipos de valor. A cópia de um `Guid` conserva o mesmo identificador. Gerar um novo GUID cria outra identidade.

O `record` gera igualdade por valor. Dois `Book` com o mesmo ID e título comparam como iguais. Com o mesmo ID e títulos diferentes, os records são diferentes, mas ainda representam, no catálogo, a mesma unidade em momentos diferentes. Nos casos de uso, a identidade do exemplar é o ID. O catálogo precisa conseguir distinguir dois exemplares físicos mesmo que ambos tenham o mesmo título.

## O que o código de fora pode fazer?

O construtor público de `Loan` prepara um estado válido. Garante que haja um código de leitor, remove espaços das bordas e normaliza a hora para UTC. Uma propriedade automática, como `ReturnedAt { get; private set; }`, oferece leitura a quem usa a classe e reserva a escrita ao próprio tipo. A propriedade calculada `IsActive` deriva a resposta da data de devolução, evitando dois campos que poderiam discordar. `sealed` impede a criação de subclasses. Deixamos uma operação pública para a transição, `Return`, que preserva a primeira devolução e impede que o horário registrado anteceda o empréstimo.

A marca `?` tem dois papéis. Em `DateTimeOffset?` o compilador usa `Nullable<DateTimeOffset>`, que pode representar um valor ou sua ausência. Já `string?` comunica à análise estática que a referência pode ser nula. As duas formas ajudam o leitor a saber quando precisa verificar `null`. A marca `!` em `null!` silencia um alerta. O construtor público inicializa `MemberCode`, e o construtor privado prepara a materialização pelo EF Core mais adiante. O operador por si só não cria texto e o banco vai impor uma restrição para esse campo.

São duas regras distintas. Uma devolução não pode anteceder a retirada e um exemplar só pode ter um empréstimo ativo. A primeira depende dos dados de um empréstimo e cabe no objeto. A segunda compara empréstimos. Quando houver várias requisições, o banco vai decidir qual retirada pode ser gravada.

## Exercício

Crie outro `Book` com o mesmo título e um novo `Guid`. Qual propriedade deve aparecer no recibo para que o sistema consiga distinguir as cópias? Teste uma devolução anterior a `BorrowedAt` em um empréstimo novo e observe a exceção. Use outro empréstimo porque um objeto já devolvido sai de `Return` antes da comparação de horários. Desfaça a chamada que provoca a exceção.

**Confira seu raciocínio.** O `BookId` liga o empréstimo à cópia que saiu. O `Id` do empréstimo distingue duas saídas da mesma cópia. Uma devolução anterior à retirada é impossível e deve falhar. Depois de uma devolução válida, a chamada repetida encontra `ReturnedAt` já preenchido e termina antes de comparar as datas. Use dois empréstimos para observar as duas regras.

Siga para [coleções e LINQ](05%20-%20Colecoes%20e%20LINQ.md) para consultar vários exemplares de uma vez.
