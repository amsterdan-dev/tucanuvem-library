# 5. Coleções, generics e LINQ

## Mapa do capítulo

- Escolher a coleção pela operação que o programa precisa fazer.
- Ler a assinatura genérica de um filtro e entender a lambda passada a ele.
- Comparar uma busca com `foreach` e com LINQ, incluindo quando cada consulta lê as fontes.

## Qual pergunta a coleção responde?

| Tipo | Operação que combina com ele | Exemplo no Circula |
| --- | --- | --- |
| `Book[]` | Ler itens por índice em um conjunto de tamanho fixo | Resultado já materializado de uma consulta |
| `List<Book>` | Manter itens numa sequência que pode crescer | Catálogo provisório em memória |
| `Dictionary<Guid, Book>` | Buscar valores por chave | Encontrar um exemplar por ID |
| `HashSet<Guid>` | Verificar presença ou manter valores únicos | IDs atualmente emprestados |

A lista permite repetir elementos e preservar a ordem de inserção. Um array também tem posições, mas o tamanho é definido na criação. Dicionário associa cada chave a um valor, e conjunto guarda as chaves em si. Dicionário e conjunto usam um código hash para encontrar candidatos e depois verificam igualdade. Chaves diferentes podem dar o mesmo hash. A igualdade é o que decide se duas chaves representam o mesmo item. Para exibir a lista ordenada por título, declare a ordenação na consulta.

O tipo genérico guarda informação em compilação. `List<Book>` recebe exemplares e `Dictionary<Guid, Book>` pede um GUID ao consultar por chave. O compilador pode rejeitar uma tentativa de usar um título no lugar do identificador. A coleção e a assinatura também preservam o tipo ao recuperar itens.

## Uma regra, duas formas de escrever

**Arquivo `src/Circula.Cli/Program.cs`**

```csharp
using Circula.Domain.Catalog;
using Circula.Domain.Circulation;

var first = new Book(Guid.NewGuid(), "O mapa da lua");
var second = new Book(Guid.NewGuid(), "Contos da biblioteca");
List<Book> books = [first, second];

var now = DateTimeOffset.UtcNow;
var loan = new Loan(Guid.NewGuid(), first.Id, "LEITOR-42", now);
List<Loan> loans = [loan];

Dictionary<Guid, Book> byId = books.ToDictionary(book => book.Id);
if (byId.TryGetValue(first.Id, out var found))
{
    Console.WriteLine($"Por ID: {found.Title}");
}

HashSet<Guid> occupied = loans
    .Where(item => item.IsActive)
    .Select(item => item.BookId)
    .ToHashSet();

var withLoop = new List<Book>();
foreach (Book book in books)
{
    if (!occupied.Contains(book.Id))
    {
        withLoop.Add(book);
    }
}

Func<Book, bool> isAvailable = book => !occupied.Contains(book.Id);
IEnumerable<Book> query = books.Where(isAvailable);
Book[] beforeReturn = query.ToArray();

Console.WriteLine($"Antes da devolução: loop {withLoop.Count}, LINQ {beforeReturn.Length}");
Console.WriteLine($"As listas iniciais são iguais: {withLoop.SequenceEqual(beforeReturn)}");

loan.Return(now.AddMinutes(10));
occupied.Remove(first.Id);

Console.WriteLine($"Snapshot antigo: {beforeReturn.Length}");
Console.WriteLine($"Mesma consulta, nova enumeração: {query.Count()}");

ListBooks(query);

static void ListBooks(IEnumerable<Book> availableBooks)
{
    foreach (Book book in availableBooks.OrderBy(book => book.Title, StringComparer.Ordinal)
                 .ThenBy(book => book.Id))
    {
        Console.WriteLine(book.Title);
    }
}
```

```bash
# dev
dotnet run --project src/Circula.Cli
```

`TryGetValue` verifica se a chave existe e fornece o exemplar pelo `out`. O dicionário neste exemplo foi criado de uma lista e é uma estrutura separada. Se adicionarmos outro exemplar só a `books`, teremos que atualizar ou reconstruir o índice por ID também. A mesma preocupação vale para `occupied`. Depois de devolver, removemos o ID do conjunto para tornar visível a diferença entre um snapshot e uma consulta executada novamente. Na API vamos tratar a mudança de estado num único lugar.

`Func<Book, bool>` é um tipo de delegate para funções que recebem `Book` e retornam `bool`. A lambda `book => !occupied.Contains(book.Id)` cria essa função e acessa o conjunto que existe ao seu redor. `Where` recebe o predicado e mantém cada elemento para o qual ele devolve `true`. `Select` muda o tipo de cada elemento. Na criação do conjunto, ele transforma empréstimos em GUIDs. A assinatura conceitual de `Where` combina uma entrada percorrível `IEnumerable<T>` e um predicado `Func<T, bool>` para produzir outra sequência do mesmo tipo `T`.

Ao repetir o experimento com `./m cli` na máquina, lembre-se de que cada chamada recria as coleções. Para investigar o momento da enumeração, compare os totais impressos **na mesma execução**.

## Quando a consulta lê o estado?

O `foreach` inicial percorre a lista imediatamente e guarda o resultado em `withLoop`. A expressão `books.Where(isAvailable)` prepara uma sequência. A avaliação do filtro só começa quando alguém a enumera. O primeiro `ToArray()` materializa um resultado com um exemplar disponível. Depois da devolução, `beforeReturn.Length` continua sendo `1`. Já `query.Count()` enumera novamente e vê `2` exemplares disponíveis.

Materializar com `ToArray()` ou `ToList()` estabiliza quais elementos fazem parte daquele resultado. Se os elementos forem objetos mutáveis, a materialização conserva referências a eles. Copiar a coleção não copia profundamente os objetos. `ToHashSet()` também executa uma consulta de imediato. É nesse ponto que o estado dos empréstimos foi transformado no conjunto de IDs do exemplo.

`OrderBy` ordena na enumeração e `ThenBy` acrescenta o desempate. É por isso que a listagem final imprime `Contos da biblioteca` antes de `O mapa da lua` com o comparador escolhido. No código que usa EF Core, `IQueryable<T>` poderá representar filtros que o provider traduz para SQL. Uma expressão válida para LINQ em memória pode não ter tradução SQL. O capítulo de consultas mostra onde vale materializar para que o banco continue fazendo o trabalho que lhe cabe. [Consultas LINQ](https://learn.microsoft.com/en-us/dotnet/csharp/linq/get-started/introduction-to-linq-queries)

## Descubra de onde vem o dado desatualizado

Comente só `occupied.Remove(first.Id);`. O empréstimo já foi devolvido. Quantos exemplares `query.Count()` vai encontrar? Rode a CLI de novo.

| Estado | `loan.IsActive` | `beforeReturn.Length` | `query.Count()` |
| --- | --- | --- | --- |
| Antes da devolução | `True` | 1 | 1 |
| Depois, sem atualizar o conjunto | `False` | 1 | 1 |
| Depois, com o conjunto atualizado | `False` | 1 | 2 |

A lambda volta a consultar `occupied`. Esse conjunto foi preenchido uma única vez e não acompanha sozinho a propriedade `IsActive`. Restaure a linha antes do exercício.

## Exercício

Adicione uma segunda cópia de `O mapa da lua` e outro empréstimo ativo para essa cópia. Acrescente os novos itens a `books` e `loans` antes de construir `byId` e `occupied`. Use `query.GroupBy(book => book.Title)` depois da devolução. Cada grupo tem um título em `Key` e uma contagem com `Count()`. Compare com os totais de `books` para descobrir por que uma biblioteca pode ter duas cópias e exibir só uma disponível.

**Confira seu raciocínio.** O agrupamento conta o que recebeu. Em `books` as duas cópias contribuem para o total. Em `query`, depois da primeira devolução, só a cópia que saiu do conjunto de ocupados entra no grupo. Agrupar primeiro pelo título e apagar a identidade das cópias dificultaria registrar qual delas voltou.

No [próximo capítulo](06%20-%20Arquivos%20e%20async.md), os títulos chegam de um arquivo.
