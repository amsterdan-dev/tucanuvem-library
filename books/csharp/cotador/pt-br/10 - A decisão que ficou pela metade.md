# 10. A decisão que ficou pela metade

Uma cotação aparece aceita, mas a mesa de expedição não recebeu o pedido. O atendente fez duas gravações. A primeira salvou o aceite. A segunda tentou registrar o envio e encontrou uma restrição. O que deveria ver o próximo atendente?

Queremos que aceite e registro de envio cheguem juntos ao banco. Uma recusa não cria envio. Duas tentativas de aceitar a mesma cotação devem deixar uma única solicitação. Chamaremos essa linha de `Dispatch`. Ela representa trabalho local pendente. Transportadora nenhuma foi contatada.

## Retire uma camada antes de criar outra

Mova a versão de `Repository<T>` para o projeto de testes. Retire primeiro do arquivo da biblioteca e acrescente logo em seguida ao arquivo da comparação.

**Em `src/Freight/Queries.cs`, substitua**

```csharp
    public Expression<Func<Quote, bool>> Criteria =>
        q => q.Status == Status.Pending && q.Cents <= MaxCents;
}

public sealed class Repository<T>(Ledger db) where T : class
{
    public void Add(T item) => db.Set<T>().Add(item);
    public List<T> All() => db.Set<T>().AsNoTracking().ToList();
}

```

**Por**

```csharp
    public Expression<Func<Quote, bool>> Criteria =>
        q => q.Status == Status.Pending && q.Cents <= MaxCents;
}

```

**Em `tests/Checks/QueryTests.cs`, substitua**

```csharp
using Microsoft.EntityFrameworkCore;
using Xunit;

public class QueryTests
```

**Por**

```csharp
using Microsoft.EntityFrameworkCore;
using Xunit;

// Alternativa preservada apenas para comparar o SQL.
public sealed class Repository<T>(Ledger db) where T : class
{
    public void Add(T item) => db.Set<T>().Add(item);
    public List<T> All() => db.Set<T>().AsNoTracking().ToList();
}

public class QueryTests
```

```bash
# Máquina
./m sql
```

A consulta `Shortlist` continua nomeando a seleção do depósito. Já `All` tirava do banco o trabalho que queríamos delegar a ele. Repare que os testes ainda permitem defender ou refutar essa escolha com dados. No código da aplicação a interface específica fica disponível para o relatório e a entrada de cotações. A decisão sobre uma cotação existente usará o contexto diretamente. Envolver uma consulta por chave e uma gravação em novas interfaces não ajudaria a demonstrar a transação.

## Unit of Work · Onde termina a operação

O [padrão Unit of Work](https://martinfowler.com/eaaCatalog/unitOfWork.html) agrupa as mudanças de uma operação para coordenar a escrita. O acompanhamento do contexto e `SaveChanges` já assumem esse papel no nosso caso. Compare com a [discussão da Microsoft sobre repositórios e EF Core](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/infrastructure-persistence-layer-implementation-entity-framework-core).

**Em `src/Freight/Ledger.cs`, substitua**

```csharp
{
    public DbSet<Quote> Quotes => Set<Quote>();
}
```

**Por**

```csharp
{
    public DbSet<Quote> Quotes => Set<Quote>();
    public DbSet<Dispatch> Dispatches => Set<Dispatch>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<Quote>().Property(q => q.Status).IsConcurrencyToken();
        model.Entity<Dispatch>().HasIndex(d => d.QuoteId).IsUnique();
        model.Entity<Dispatch>().HasOne<Quote>().WithMany().HasForeignKey(d => d.QuoteId);
    }
}
```

**Arquivo `src/Freight/Booking.cs`**

```csharp
using Microsoft.EntityFrameworkCore;

namespace Freight;

public sealed class Dispatch
{
    public int Id { get; private set; }
    public Guid QuoteId { get; init; }
}

public sealed class Booking(Ledger db)
{
    public Status Decide(Guid id, bool accept)
    {
        var quote = db.Quotes.SingleOrDefault(q => q.Id == id)
            ?? throw new KeyNotFoundException();
        var changed = accept ? quote.Accept() : quote.Decline();
        if (!changed) return quote.Status;

        if (accept) db.Dispatches.Add(new Dispatch { QuoteId = id });
        db.SaveChanges();
        return quote.Status;
    }
}
```

Leia `Decide` de cima para baixo. Ele carrega, pede a transição, retorna cedo se for repetição e prepara o envio apenas no aceite novo. Uma chamada a `SaveChanges` confirma as mudanças juntas no SQLite. O índice único reforça a regra de um envio por cotação e a chave estrangeira exige que a cotação exista.

A propriedade `Status` participa da condição da atualização. Quando dois contextos leram `Pending` e um já confirmou a mudança, a atualização da cópia antiga não encontra aquela linha pendente. O EF pode sinalizar [conflito de concorrência otimista](https://learn.microsoft.com/en-us/ef/core/saving/concurrency). A proteção cobre essa transição. Outras propriedades ou transições que voltassem ao mesmo valor exigiriam rever o marcador.

## Produza uma falha depois da primeira escrita

## Pare a operação no meio

O teste de repetição mostra quantos envios restam quando tudo dá certo. Agora imagine que a coleta seja recusada porque o banco não conseguiu registrar o envio. Joana deve encontrar uma cotação aceita sem coleta ou uma cotação que ainda pode aceitar? Desenhe o estado da cotação e a lista de envios antes da falha, logo depois e após tentar de novo.

Vamos instalar uma regra temporária no SQLite da prova. Toda tentativa de inserir um envio produzirá o erro “sem coleta”. O teste chama o mesmo `Booking.Decide` usado pelo balcão. Em seguida abre outro contexto para consultar o banco. O objeto que tentou aceitar ainda pode conter a mudança em memória. Consultá-lo esconderia justamente o que queremos medir.

**Arquivo `tests/Checks/TransactionTests.cs`**

```csharp
using Freight;
using Microsoft.EntityFrameworkCore;
using Xunit;

public class TransactionTests
{
    private static Guid Seed(Lab lab)
    {
        using var db = lab.Open();
        var quote = new Quote(new Offer("norte", 1321));
        new Quotes(db).Add(quote);
        db.SaveChanges();
        return quote.Id;
    }

    [Theory]
    [InlineData(true, Status.Accepted, 1)]
    [InlineData(false, Status.Declined, 0)]
    public void RepetirNaoDuplicaEnvio(bool accept, Status expected, int count)
    {
        using var lab = new Lab();
        var id = Seed(lab);
        for (int i = 0; i < 2; i++)
        {
            using var db = lab.Open();
            Assert.Equal(expected, new Booking(db).Decide(id, accept));
        }
        using var read = lab.Open();
        Assert.Equal(count, read.Dispatches.Count(d => d.QuoteId == id));
        Assert.Equal(expected, read.Quotes.Single().Status);
    }

    [Fact]
    public void DuasLeiturasNaoPermitemSobrescreverADecisao()
    {
        using var lab = new Lab();
        var id = Seed(lab);
        using var stale = lab.Open();
        var old = stale.Quotes.Single();
        using (var fresh = lab.Open()) new Booking(fresh).Decide(id, true);
        old.Decline();
        Assert.Throws<DbUpdateConcurrencyException>(() => stale.SaveChanges());
        using var read = lab.Open();
        Assert.Equal(Status.Accepted, read.Quotes.Single().Status);
    }

    [Fact]
    public void FalhaNoEnvioMantemCotacaoPendente()
    {
        using var lab = new Lab();
        var id = Seed(lab);
        using (var write = lab.Open())
        {
            write.Database.ExecuteSqlRaw("""
                CREATE TRIGGER interromper BEFORE INSERT ON Dispatches
                BEGIN SELECT RAISE(ABORT, 'sem coleta'); END;
                """);
            var error = Assert.Throws<DbUpdateException>(() =>
                new Booking(write).Decide(id, true));
            Assert.Contains("sem coleta", error.InnerException!.Message);
        }

        using (var check = lab.Open())
        {
            Assert.Equal(Status.Pending, check.Quotes.Single(q => q.Id == id).Status);
            Assert.Empty(check.Dispatches.ToList());
            check.Database.ExecuteSqlRaw("DROP TRIGGER interromper");
        }

        using (var retry = lab.Open())
            Assert.Equal(Status.Accepted, new Booking(retry).Decide(id, true));

        using var read = lab.Open();
        Assert.Equal(id, Assert.Single(read.Dispatches.ToList()).QuoteId);
        Assert.Equal(Status.Accepted, read.Quotes.Single(q => q.Id == id).Status);
    }

    [Theory]
    [InlineData(false, Status.Accepted)]
    [InlineData(true, Status.Pending)]
    public void DuasGravacoesComFalhaNoMeio(bool protect, Status expected)
    {
        using var lab = new Lab();
        var id = Seed(lab);
        using (var db = lab.Open())
        {
            using var tx = protect ? db.Database.BeginTransaction() : null;
            db.Quotes.Single().Accept();
            db.SaveChanges();
            db.Dispatches.Add(new Dispatch { QuoteId = id });
            db.Dispatches.Add(new Dispatch { QuoteId = id });
            var failure = Assert.Throws<DbUpdateException>(() => db.SaveChanges());
            Assert.Contains("UNIQUE", failure.InnerException!.Message);
            tx?.Rollback();
        }
        using var read = lab.Open();
        Assert.Equal(expected, read.Quotes.Single().Status);
        Assert.Empty(read.Dispatches.ToList());
    }
}
```

```bash
# Máquina
./m only TransactionTests
./m test
```

Os 44 exemplos passam. Reconstrua o último caso em câmera lenta. O primeiro `SaveChanges` aceita. Depois tentamos inserir dois envios da mesma cotação. O índice único rejeita a segunda gravação. Conferimos a causa do erro e lemos de outro contexto.

| Limite da transação | Situação lida | Envios |
| --- | --- | ---: |
| Cada gravação por conta própria | Aceita | 0 |
| Transação externa com reversão | Pendente | 0 |

A primeira linha é o defeito reproduzido. Na segunda, revertemos explicitamente a transação que envolve as duas chamadas. A [documentação sobre transações do EF Core](https://learn.microsoft.com/en-us/ef/core/saving/transactions) explica a garantia de uma gravação e o controle manual quando há mais de uma. Nosso serviço normal precisa de uma única gravação.

## A demonstração também protege o programa?

A experiência com duas gravações ensina o efeito de uma transação. Se alguém dividisse `Booking.Decide` em duas gravações, aquele experimento isolado continuaria dando o mesmo resultado. Em uma cópia, acrescente `db.SaveChanges();` logo antes de `if (accept) db.Dispatches.Add(...)`. Rode `./m only TransactionTests` e restaure o arquivo.

**Conferência.** `FalhaNoEnvioMantemCotacaoPendente` encontra `Accepted` no lugar de `Pending`. A primeira gravação já confirmou o aceite. Com a versão original, a cotação continua pendente e a lista continua vazia. Depois de retirar o gatilho, uma nova tentativa confirma a mesma cotação e deixa exatamente um envio com o identificador dela. Essa última tentativa distingue recuperação de uma operação que simplesmente nunca consegue aceitar.

## Exercício · Uma leitura antiga

Retire temporariamente a configuração de concorrência e rode `./m only TransactionTests`. O índice único salvaria a decisão de Joana?

**Resposta comentada.** A cópia antiga tenta recusar e não insere outra remessa. O índice não percebe essa alteração. Sem a condição sobre o estado original, a atualização pode sobrescrever o aceite. Restaure a configuração. O experimento intercala duas leituras em ordem controlada. Uma prova de carga com escritores simultâneos seria outra investigação.

**A seguir** · [A transportadora que pesa em onças](11%20-%20A%20transportadora%20que%20pesa%20em%20on%C3%A7as.md)
